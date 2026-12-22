using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Artigo33.Combat;
using Artigo33.Tests.InventoryEquipment;
using UnityEngine;

namespace Artigo33
{
    // Only attached to the local WorldScene player. Remote visuals never run the local input stack.
    [DefaultExecutionOrder(100)]
    public sealed class WorldPresence : MonoBehaviour, IConfirmedHealth
    {
        [Serializable] sealed class Command
        {
            public int protocol = 2, seq, phone;
            public float x, y, z, look, pitch;
            public bool aim, reload, recoil;
            public string lightLease, exitLease;
        }

        [Serializable] sealed class Frame { public State[] players; public Lighting[] lights; public WorldDropData[] drops; public RollResult roll = null; }
        [Serializable] public sealed class WorldDropData { public string id,itemCode,itemName,category,iconKey,prefabKey,expiresAt; public int quantity; public float x,y,z; public Vector3 Position => new(x,y,z); }
        [Serializable] sealed class ClaimInput { public string requestId; public int quantity; }
        [Serializable] sealed class ClaimResult { public bool accepted; public int quantity; }
        [Serializable] sealed class RollInput { public string requestId; public int count, faces, modifier; }
        [Serializable] public sealed class RollResult
        {
            public string id, characterId;
            public int faces, modifier, total;
            public int[] values;
        }

        public event Action<RollResult> RollReceived;

        // Reuse requestId on transport retries. Only the world frame raises RollReceived.
        public Task<RollResult> RollAsync(Guid requestId, int count, int faces, int modifier)
        {
            if (!HasWorldSnapshot) throw new InvalidOperationException("Mundo desconectado.");
            return api.Send<RollResult>("POST", "/characters/" + character + "/rolls",
                new RollInput { requestId = requestId.ToString(), count = count, faces = faces, modifier = modifier });
        }
        [Serializable] sealed class Lighting
        {
            public string vehicle;
            public bool on;
            public float doorAge;
        }
        [Serializable] sealed class State
        {
            public string id, name, vehicle, seat;
            public int protocol, ack, phone, recoil;
            public int hp = 0, maxHp = 0, hpVersion = 0;
            public float x, y, z, yaw, vx, vy, vz, look, pitch, phoneAge, reloadAge;
            public bool aim, armed, reload;
            // Missing protocol/y is the explicit v1 legacy snapshot contract.
            public Vector3 Position => new(x, protocol >= 2 ? y : 1f, z);
            public Quaternion Rotation => Quaternion.Euler(0, yaw, 0);
        }

        [Serializable] sealed class RespawnInput { public string requestId; public int hpVersion; }
        sealed class WorldProtocolMismatchException : Exception
        {
            public WorldProtocolMismatchException() : base("World protocol v2 required.") { }
        }
        State ownerState;
        readonly List<WorldDropData> worldDrops = new();
        internal IReadOnlyList<WorldDropData> Drops => worldDrops;
        internal event Action DropsChanged;

        public bool TryGetHealth(string characterId, out float current, out float maximum)
        {
            current = maximum = 0;
            if (!HasWorldSnapshot || string.IsNullOrEmpty(characterId)) return false;
            var state = characterId == character ? ownerState :
                others.TryGetValue(characterId, out var remote) ? remote.state : null;
            if (state == null || state.maxHp <= 0) return false;
            current = state.hp;
            maximum = state.maxHp;
            return true;
        }

        public Task RespawnAsync(Guid requestId)
        {
            if (!HasWorldSnapshot || ownerState == null || ownerState.hp != 0)
                throw new InvalidOperationException("Renascimento indisponivel.");
            return api.Send<CharacterData>("POST", "/characters/" + character + "/respawn",
                new RespawnInput { requestId = requestId.ToString(), hpVersion = ownerState.hpVersion });
        }

        sealed class Remote
        {
            public State state;
            public BodyAnimation body;
            public Transform seatVisual;
            public Vector3 start;
            public Quaternion rotation;
            public float time;
            public int frame;
            public int recoil;
        }

        const float Step = .05f;
        readonly Dictionary<string, Remote> others = new();
        readonly Dictionary<string, PoloLighting> lights = new();
        readonly List<string> missing = new();
        readonly Queue<(int seq, Vector3 delta)> pending = new();
        readonly CancellationTokenSource lifetime = new();
        readonly Command input = new();
        ApiClient api;
        string character;
        GameObject template;
        PlayerCameraController view;
        PlayerController movement;
        CharacterController motor;
        PhoneInventoryTest phone;
        LocalPistol pistol;
        VehicleInteraction[] seats;
        ClientWebSocket socket;
        Task sending;
        bool ready, seated, recoil;
        internal bool HasWorldSnapshot => ready && Current;
        internal string ConnectionStatus => status;
        float elapsed, lastFrame, lastSent;
        float nextVerticalDiagnostic, lastSentVertical;
        Vector3 unsent, outstanding, correction;
        int frame, retries;
        string status = "Conectando ao mundo…";

        internal void Bind(ApiClient client, string id, GameObject visual, PlayerCameraController camera)
        {
            api = client;
            character = id;
            template = visual;
            view = camera;
            movement = GetComponent<PlayerController>();
            motor = GetComponent<CharacterController>();
            phone = GetComponent<PhoneInventoryTest>();
            pistol = GetComponent<LocalPistol>();
            if (pistol) { pistol.AttackBlocked = true; pistol.PredictedShot += OnShot; }
            seats = FindObjectsByType<VehicleInteraction>();
            foreach (var lighting in FindObjectsByType<PoloLighting>(FindObjectsInactive.Include))
            {
                var vehicle = lighting.GetComponent<VehicleController>();
                if (vehicle && !string.IsNullOrEmpty(vehicle.vehicleId))
                    lights[vehicle.vehicleId] = lighting;
            }
            movement.WorldReady = false;
            _ = Connect(lifetime.Token);
        }

        internal async Task<bool> ClaimDropAsync(string dropId, int quantity)
        {
            if (!HasWorldSnapshot || string.IsNullOrEmpty(dropId) || quantity < 1) return false;
            var result = await api.Send<ClaimResult>("POST", "/characters/" + character + "/drops/" + dropId + "/claim",
                new ClaimInput { requestId = Guid.NewGuid().ToString(), quantity = quantity });
            return result != null && result.accepted;
        }

        internal void RequestLights(string lease, bool exiting)
        {
            bool canSend = ready && seated && Current && socket?.State == WebSocketState.Open;
#if DEBUG || UNITY_EDITOR
            Debug.Log($"[PoloLighting] Pedido WebSocket. pronto={ready}, sentado={seated}, personagemAtual={Current}, socketAberto={socket?.State == WebSocketState.Open}", this);
#endif
            if (!canSend) return;
            if (exiting) input.exitLease = lease;
            else input.lightLease = lease;
        }

        void OnShot(uint sequence, Vector3 origin, Vector3 point, bool hit)
        {
            if (ready && !seated) recoil = true;
        }

        bool Current => this && isActiveAndEnabled && GameManager.Instance &&
            GameManager.Instance.Characters.Selected?.id == character;

        async Task Connect(CancellationToken stop)
        {
            string stale = null;
            var buffer = new byte[65536];
            while (!stop.IsCancellationRequested && Current)
            {
                try
                {
                    bool renewed = stale != null;
                    var token = await api.WorldAccess(stale);
                    stale = null;
                    if (stop.IsCancellationRequested || !Current) return;
                    if (retries > 0)
                    {
                        await GameManager.Instance.Characters.Reload();
                        if (stop.IsCancellationRequested || !Current) return;
                    }
                    var address = new UriBuilder(ApiConfig.Address()) { Path = "/world" };
                    address.Scheme = address.Scheme == "https" ? "wss" : "ws";
                    using var connection = new ClientWebSocket();
                    connection.Options.SetRequestHeader("Authorization", "Bearer " + token);
                    connection.Options.SetRequestHeader("X-Character-Id", character);
                    connection.Options.SetRequestHeader("X-World-Protocol", "2");
                    socket = connection;
                    using (var deadline = CancellationTokenSource.CreateLinkedTokenSource(stop))
                    {
                        deadline.CancelAfter(20000);
                        await connection.ConnectAsync(address.Uri, deadline.Token);
                    }
                    lastFrame = Time.realtimeSinceStartup;
                    while (!stop.IsCancellationRequested && Current && connection.State == WebSocketState.Open)
                    {
                        int length = 0;
                        WebSocketReceiveResult part;
                        do
                        {
                            if (length == buffer.Length) throw new WebSocketException();
                            part = await connection.ReceiveAsync(new ArraySegment<byte>(buffer, length, buffer.Length-length), stop);
                            if (stop.IsCancellationRequested || !Current) return;
                            if (part.MessageType == WebSocketMessageType.Close)
                            {
                                int code = (int)(part.CloseStatus ?? WebSocketCloseStatus.Empty);
                                if (code == 4003) { status = "Outro personagem ou sessão assumiu a conexão."; return; }
                                if (code == 4004 || (code == 4001 && renewed && !ready))
                                { status = "Sessão inválida. Entre novamente."; return; }
                                if (code == 4005) { status = "Atualize o ARTIGO33 para entrar no mundo multiplayer."; return; }
                                if (code == 4001) stale = token;
                                break;
                            }
                            if (part.MessageType != WebSocketMessageType.Text) throw new WebSocketException();
                            length += part.Count;
                        } while (!part.EndOfMessage);
                        if (part.MessageType == WebSocketMessageType.Close) break;
                        Apply(JsonUtility.FromJson<Frame>(Encoding.UTF8.GetString(buffer, 0, length)));
                    }
                }
                catch (Exception error)
                {
                    if (stop.IsCancellationRequested || !Current) return;
                    if (error is WorldProtocolMismatchException)
                    {
                        status = "Servidor requer uma versao atualizada para entrar no mundo multiplayer.";
                        return;
                    }
                    if (error is ApiException apiError && apiError.Status == 401)
                    {
                        status = "Sessão expirada. Entre novamente.";
                        return;
                    }
                    if (retries == 0) Debug.LogWarning("Conexão com o mundo interrompida: " + error.GetType().Name);
                }
                finally
                {
                    socket = null;
                    if (this) ResetSession();
                }
                if (stop.IsCancellationRequested || !Current) return;
                status = "Reconectando ao mundo…";
                try { await Task.Delay(Math.Min(15000, 500 << Math.Min(5, retries++)), stop); }
                catch (OperationCanceledException) { return; }
            }
        }

        void Apply(Frame update)
        {
            if (update?.players == null) throw new WebSocketException();
            var owner = Array.Find(update.players, p => p.id == character);
            if (owner == null) throw new WebSocketException();
            if (update.players.Any(p => p.protocol != 2)) throw new WorldProtocolMismatchException();
            lastFrame = Time.realtimeSinceStartup;
            retries = 0;
            frame++;
            ownerState = owner;
            worldDrops.Clear();
            if (update.drops != null) worldDrops.AddRange(update.drops);
            DropsChanged?.Invoke();
            var selected = GameManager.Instance.Characters.Selected;
            if (owner.hpVersion >= selected.hpVersion)
            {
                selected.hp = owner.hp;
                selected.maxHp = owner.maxHp;
                selected.hpVersion = owner.hpVersion;
            }
            if (pistol) pistol.AttackBlocked = owner.hp <= 0;
            if (owner.hp <= 0) recoil = false;
            Reconcile(owner);
            ready = true;
            if (!string.IsNullOrEmpty(update.roll?.id))
            {
                try { RollReceived?.Invoke(update.roll); }
                catch (Exception error) { Debug.LogException(error, this); }
            }
            if (update.lights != null)
                foreach (var state in update.lights)
                {
                    bool found = lights.TryGetValue(state.vehicle, out var lighting) && lighting;
#if DEBUG || UNITY_EDITOR
                    Debug.Log($"[PoloLighting] Estado recebido do servidor. veículo={state.vehicle}, ligado={state.on}, componenteEncontrado={found}", this);
#endif
                    if (found && lighting.isActiveAndEnabled)
                        lighting.Present(state.on, state.doorAge);
                }
            foreach (var state in update.players)
            {
                if (state == owner) continue;
                if (!others.TryGetValue(state.id, out var remote))
                    others.Add(state.id, remote = new Remote());
                remote.frame = frame;
                remote.state = state;
                remote.time = Time.unscaledTime;
                if (!string.IsNullOrEmpty(state.vehicle))
                {
                    if (remote.body) RemoveVisual(remote);
                    BindSeat(remote);
                    continue;
                }
                if (!ReferenceEquals(remote.seatVisual, null)) RemoveVisual(remote);
                if (!remote.body)
                {
                    var root = new GameObject("Jogador remoto");
                    root.transform.SetPositionAndRotation(state.Position, state.Rotation);
                    var visual = Instantiate(template, root.transform, false);
                    visual.SetActive(true);
                    remote.body = root.AddComponent<BodyAnimation>();
                    remote.recoil = state.recoil;
                    remote.body.BindRemote(visual.GetComponentInChildren<Animator>(), view, state.id, state.name);
                }
                remote.start = remote.body.transform.position;
                remote.rotation = remote.body.transform.rotation;
            }
            missing.Clear();
            foreach (var entry in others)
                if (entry.Value.frame != frame) missing.Add(entry.Key);
            foreach (var id in missing) { RemoveVisual(others[id]); others.Remove(id); }
        }

        void BindSeat(Remote remote)
        {
            var state = remote.state;
            Transform visual = null;
            foreach (var slot in seats)
                if (slot && slot.Car && slot.Car.vehicleId == state.vehicle && slot.seatId == state.seat)
                { visual = slot.RemoteVisual; break; }
            if (ReferenceEquals(remote.seatVisual, visual)) return;
            RemoveVisual(remote);
            if (!visual) return;
            remote.seatVisual = visual;
            var rig = visual.GetComponentInChildren<Animator>();
            if (rig && rig.isHuman) view.RegisterNameTag(visual, rig.GetBoneTransform(HumanBodyBones.Head), state.id, state.name);
        }

        void RemoveVisual(Remote remote)
        {
            if (remote.body)
            {
                remote.body.gameObject.SetActive(false);
                Destroy(remote.body.gameObject);
                remote.body = null;
            }
            if (view && !ReferenceEquals(remote.seatVisual, null)) view.UnregisterNameTag(remote.seatVisual);
            remote.seatVisual = null;
        }

        void Reconcile(State owner)
        {
            bool riding = !string.IsNullOrEmpty(owner.vehicle);
            while (pending.Count > 0 && pending.Peek().seq <= owner.ack)
                outstanding -= pending.Dequeue().delta;
            movement.WorldReady = !riding;
            correction = Vector3.zero;
            if (!riding && motor.enabled && movement.enabled)
            {
                var expected = owner.Position + outstanding + unsent;
                correction = Vector3.ProjectOnPlane(expected - transform.position, Vector3.up);
                if (!ready || seated || correction.sqrMagnitude > 4f)
                {
                    motor.enabled = false;
                    transform.SetPositionAndRotation(expected, owner.Rotation);
                    motor.enabled = true;
                    correction = Vector3.zero;
                }
                else if (pending.Count == 0 && unsent.sqrMagnitude < .00001f)
                    transform.rotation = owner.Rotation;
            }
            seated = riding;
        }

        void Update()
        {
            if (!Current) { enabled = false; return; }
            if (socket?.State == WebSocketState.Open && Time.realtimeSinceStartup-lastFrame > 12f)
                socket.Abort();
            if (!ready) return;
            foreach (var remote in others.Values)
            {
                if (!remote.body) continue;
                var state = remote.state;
                var root = remote.body.transform;
                float age = Time.unscaledTime - remote.time;
                float t = Mathf.Clamp01(age / .1f);
                root.SetPositionAndRotation(Vector3.Lerp(remote.start, state.Position, t),
                    Quaternion.Slerp(remote.rotation, state.Rotation, t));
                var velocity = new Vector3(state.vx, 0, state.vz);
                var local = root.InverseTransformDirection(velocity) / 5f;
                var look = Quaternion.Euler(-state.pitch, state.look, 0);
                float alignment = Vector3.Dot(velocity.normalized, Quaternion.Euler(0,state.look,0) * Vector3.forward);
                remote.body.PresentRemote(new Vector2(local.x,local.z), state.aim, alignment, state.pitch, .45f,
                    look, state.armed, state.reload, state.reloadAge + age,
                    (PhoneInventoryTest.PhonePhase)state.phone, state.phoneAge + age);
                if (state.recoil > remote.recoil) remote.body.PresentShot((uint)state.recoil);
                remote.recoil = state.recoil;
            }
            if (socket?.State != WebSocketState.Open) return;
            bool walking = motor.enabled && movement.enabled && !seated;
            if (walking)
            {
                unsent += movement.PredictedStep;
                if (correction.sqrMagnitude > .000001f)
                {
                    var delta = correction * (1 - Mathf.Exp(-12 * Time.unscaledDeltaTime));
                    motor.Move(delta);
                    correction -= delta;
                }
            }
            else { unsent = correction = Vector3.zero; }
            // Bound prediction after a stalled frame and serialize sends even below 20 FPS.
            elapsed = Mathf.Min(elapsed + Time.unscaledDeltaTime, 4 * Step);
            var planar = Vector2.ClampMagnitude(new Vector2(unsent.x, unsent.z), elapsed * 5f);
            unsent.x = planar.x;
            unsent.z = planar.y;
            unsent.y = Mathf.Clamp(unsent.y, -elapsed * 25f, elapsed * 25f);
            while (elapsed >= Step)
            {
                if (pending.Count >= 40) { socket.Abort(); return; }
                SendStep(walking);
            }
        }

        void SendStep(bool walking)
        {
            var requested = unsent * (Step / elapsed);
            var planar = Vector2.ClampMagnitude(new Vector2(requested.x, requested.z), .25f);
            var displacement = new Vector3(planar.x, Mathf.Clamp(requested.y, -1.25f, 1.25f), planar.y);
            elapsed -= Step;
            unsent -= displacement;
            input.x = displacement.x * 4;
            input.y = displacement.y * 4;
            input.z = displacement.z * 4;
            bool aim = walking && movement.WorldAim;
            int phase = walking && phone ? (int)phone.State : 0;
            bool reload = walking && pistol && pistol.Ammo?.Reloading == true;
            if (string.IsNullOrEmpty(input.lightLease) && string.IsNullOrEmpty(input.exitLease) &&
                !recoil && !aim && !input.aim && input.phone == phase && input.reload == reload &&
                input.x == 0 && input.z == 0 && displacement.sqrMagnitude < .00000001f &&
                Time.realtimeSinceStartup - lastSent < 1f) return;
            lastSent = Time.realtimeSinceStartup;
            var lookDirection = aim ? movement.WorldLook * Vector3.forward : transform.forward;
            input.seq++;
            input.protocol = 2;
            input.look = Mathf.Atan2(lookDirection.x,lookDirection.z)*Mathf.Rad2Deg;
            input.pitch = Mathf.Asin(Mathf.Clamp(lookDirection.y,-1,1))*Mathf.Rad2Deg;
            input.aim = aim;
            input.phone = phase;
            input.reload = reload;
            input.recoil = walking && recoil;
            lastSentVertical = displacement.y;
            recoil = false;
            pending.Enqueue((input.seq, displacement));
            outstanding += displacement;
            string json = JsonUtility.ToJson(input);
            sending = Send(socket, Encoding.UTF8.GetBytes(json), lifetime.Token, sending,
                !string.IsNullOrEmpty(input.lightLease));
#if DEBUG || UNITY_EDITOR
            if (!string.IsNullOrEmpty(input.lightLease)) Debug.Log("[PoloLighting] JSON de iluminação serializado. Campos lightLease/exitLease presentes, valores ocultos.", this);
#endif
            input.lightLease = input.exitLease = null;
        }

        async Task Send(ClientWebSocket connection, byte[] data, CancellationToken stop, Task previous, bool lightingCommand)
        {
            try
            {
                if (previous != null) await previous.ConfigureAwait(false);
                if (stop.IsCancellationRequested || connection.State != WebSocketState.Open)
                {
#if DEBUG || UNITY_EDITOR
                    if (lightingCommand && this) Debug.LogWarning($"[PoloLighting] Envio descartado antes do WebSocket. cancelado={stop.IsCancellationRequested}, estado={connection.State}.", this);
#endif
                    return;
                }
                await connection.SendAsync(new ArraySegment<byte>(data), WebSocketMessageType.Text, true, stop).ConfigureAwait(false);
#if DEBUG || UNITY_EDITOR
                if (lightingCommand && this) Debug.Log("[PoloLighting] Envio WebSocket concluído.", this);
#endif
            }
            catch (Exception error)
            {
#if DEBUG || UNITY_EDITOR
                if (lightingCommand && this) Debug.LogWarning($"[PoloLighting] Falha no envio WebSocket: {error.GetType().Name}.", this);
#else
                _ = error; // Release builds omit the diagnostic message.
#endif
                if (!stop.IsCancellationRequested) connection.Abort();
            }
        }

        void OnGUI()
        {
            if (ready && view) view.DrawNameTags(transform);
            else if (!string.IsNullOrEmpty(status))
            {
                using (Artigo33WorldUi.Begin())
                    Artigo33WorldUi.DrawStatus(new Rect(14, Screen.height - 54, Mathf.Min(460, Screen.width - 28), 38), status,
                        status.IndexOf("falh", StringComparison.OrdinalIgnoreCase) >= 0);
            }
        }

#if DEVELOPMENT_BUILD || UNITY_EDITOR
        void LateUpdate()
        {
            if (!ready || Time.unscaledTime < nextVerticalDiagnostic) return;
            nextVerticalDiagnostic = Time.unscaledTime + 1f;
            float capsuleBottom = motor ? motor.bounds.min.y : float.NaN;
            var remote = others.Values.FirstOrDefault(item => item.body);
            if (remote?.body)
            {
                var animator = remote.body.GetComponentInChildren<Animator>();
                float feetClearance = float.NaN;
                float remoteFootY = float.NaN;
                float surfaceY = float.NaN;
                if (animator && animator.isHuman)
                {
                    var left = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                    var right = animator.GetBoneTransform(HumanBodyBones.RightFoot);
                    if (left && right)
                    {
                        remoteFootY = (left.position.y + right.position.y) * .5f;
                        if (Physics.Raycast(new Vector3(left.position.x, remoteFootY + .2f, left.position.z),
                                Vector3.down, out var hit, 3f, ~0, QueryTriggerInteraction.Ignore))
                        {
                            surfaceY = hit.point.y;
                            feetClearance = remoteFootY - surfaceY;
                        }
                    }
                }
                Debug.Log($"[WorldVertical] localRoot=({transform.position.x:F3},{transform.position.y:F3},{transform.position.z:F3}) capsuleBottomY={capsuleBottom:F3} sentDeltaY={lastSentVertical:F3} ownerServer=({ownerState?.x ?? float.NaN:F3},{ownerState?.y ?? float.NaN:F3},{ownerState?.z ?? float.NaN:F3}) ownerDeltaY={(ownerState?.y ?? float.NaN)-transform.position.y:F3} remoteState=({remote.state.x:F3},{remote.state.y:F3},{remote.state.z:F3}) remoteRoot=({remote.body.transform.position.x:F3},{remote.body.transform.position.y:F3},{remote.body.transform.position.z:F3}) remoteYError={remote.body.transform.position.y-remote.state.y:F3} remoteFootY={remoteFootY:F3} surfaceY={surfaceY:F3} remoteFeetClearance={feetClearance:F3}", this);
            }
        }
#endif

        void ResetSession()
        {
            input.lightLease = input.exitLease = null;
            foreach (var lighting in lights.Values)
                if (lighting && lighting.isActiveAndEnabled) lighting.Present(false, -1);
            ready = seated = recoil = false;
            ownerState = null;
            if (pistol) pistol.AttackBlocked = true;
            if (movement) movement.WorldReady = false;
            foreach (var remote in others.Values) RemoveVisual(remote);
            others.Clear();
            pending.Clear();
            unsent = outstanding = correction = Vector3.zero;
            elapsed = input.seq = 0;
            sending = null;
        }

        void OnDisable()
        {
            if (pistol) pistol.PredictedShot -= OnShot;
            lifetime.Cancel();
            socket?.Abort();
            ResetSession();
        }

        void OnDestroy()
        {
            if (template) Destroy(template);
            lifetime.Dispose();
        }
    }
}
