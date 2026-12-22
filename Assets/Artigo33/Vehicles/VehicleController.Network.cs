using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Artigo33
{
    public sealed partial class VehicleController
    {
        [Serializable] sealed class SeatRequest
        {
            public string action, seat, lease;
            public float[] motion = Array.Empty<float>();
        }
        [Serializable] sealed class PoseData
        {
            public float x,y,z,qx,qy,qz,qw,speed;
            public Vector3 Position => new(x,y,z);
            public Quaternion Rotation => new(qx,qy,qz,qw);
        }
        [Serializable] sealed class Reply
        {
            public string lease;
            public string[] occupied;
            public PoseData pose, correction;
            public bool corrected;
        }

        [SerializeField] GameObject occupantVisual;
        VehicleInteraction[] slots;
        ApiClient api;
        string path, owner, held, token;
        string[] occupied;
        bool reading, renewing, entering, following;
        double poll, refresh, deadline, lastRead;
        int generation;
        PoseData target;
        static double Now => Time.realtimeSinceStartupAsDouble;

        internal void Connect(ApiClient client)
        {
            if (string.IsNullOrWhiteSpace(vehicleId)) return;
            slots = GetComponents<VehicleInteraction>();
            api = client;
            path = "/vehicles/" + Uri.EscapeDataString(vehicleId);
        }

        internal bool Owns(string seat) => held == seat && token != null && Now < deadline;
        internal void RequestLights(string character, WorldPresence world, bool exiting = false)
        {
            bool authorized = character == owner && held != null && Owns(held) && (exiting || held == "driver");
#if DEBUG || UNITY_EDITOR
            Debug.Log($"[PoloLighting] Validação local do comando. autorizado={authorized}, reservaAtiva={held != null && Owns(held)}, assentoMotorista={held == "driver"}", this);
#endif
            if (authorized)
                world.RequestLights(token, exiting);
        }

        internal bool Available(string seat) => Owns(seat) ||
            (occupied != null && Now - lastRead < 5 && Array.IndexOf(occupied, seat) < 0);

        void Update()
        {
            if (api == null) return;
            if (occupied != null && Now - lastRead >= 5)
            {
                occupied = null;
                foreach (var slot in slots)
                    if (slot) slot.ShowRemote(null);
            }
            if (held != null && Now >= deadline) Leave(owner, held);
            if (held != null && !renewing && Now >= refresh) Renew();
            if (!reading && !entering && Now >= poll) Read();
            if (held == "driver") return;
            if (!following || target == null) return;
            float t = 1 - Mathf.Exp(-8 * Time.deltaTime);
            transform.SetPositionAndRotation(Vector3.Lerp(transform.position, target.Position, t),
                Quaternion.Slerp(transform.rotation, target.Rotation, t));
        }

        void Follow(bool remote)
        {
            if (remote == following) return;
            following = remote;
            if (!remote) { ActivateLocalPrototype(); return; }
            Body.collisionDetectionMode = CollisionDetectionMode.Discrete;
            Body.isKinematic = true;
        }

        async void Read()
        {
            reading = true;
            int version = generation;
            try
            {
                var result = await api.Send<Reply>("GET", path);
                if (!this || !isActiveAndEnabled || generation != version || result?.pose == null || result.occupied == null) return;
                occupied = result.occupied;
                lastRead = Now;
                foreach (var slot in slots)
                    if (slot) slot.ShowRemote(held != slot.seatId && Array.IndexOf(occupied, slot.seatId) >= 0
                        ? occupantVisual : null);
                if (held == "driver") { poll = Now + 1; return; }
                bool remote = Array.IndexOf(occupied, "driver") >= 0;
                target = result.pose;
                if ((!remote && following) || (!following && Vector3.Distance(transform.position,target.Position) > .5f))
                    Snap(target);
                Follow(remote);
            }
            catch (Exception) { poll = Now + 3; return; }
            finally { reading = false; }
            poll = Now + (following ? .25 : 2);
        }

        void Snap(PoseData pose)
        {
            if (!Body.isKinematic)
            {
                Body.linearVelocity = Vector3.zero;
                Body.angularVelocity = Vector3.zero;
            }
            Body.position = pose.Position;
            Body.rotation = pose.Rotation;
        }

        async Task<Reply> Send(string character, SeatRequest request) =>
            await api.Send<Reply>("POST", path + "/" + character, request);

        internal async Task<bool> Enter(string character, string seat)
        {
            if (api == null || held != null || entering) return false;
            entering = true;
            generation++;
            double sent = Now;
            try
            {
                var result = await Send(character, new SeatRequest { action="enter", seat=seat, lease="" });
                if (string.IsNullOrEmpty(result?.lease)) return false;
                if (!this || !isActiveAndEnabled || Now >= sent + 12 || result.pose == null ||
                    Vector3.Distance(transform.position, result.pose.Position) > .6f)
                {
                    Drop(character, seat, result.lease);
                    return false;
                }
                owner = character;
                held = seat;
                token = result.lease;
                deadline = sent + 12;
                refresh = 0;
                foreach (var slot in slots)
                    if (slot && slot.seatId == seat) slot.ShowRemote(null);
                if (seat == "driver") Follow(false);
                return true;
            }
            catch (Exception e) { Debug.LogWarning("Reserva do banco recusada. " + e.Message); return false; }
            finally { entering = false; poll = 0; }
        }

        async void Renew()
        {
            renewing = true;
            double sent = Now;
            var request = new SeatRequest { action="renew", seat=held, lease=token };
            if (held == "driver")
            {
                var p = Body.position;
                var q = Body.rotation;
                request.motion = new[] { p.x,p.y,p.z,q.x,q.y,q.z,q.w,Speed };
            }
            try
            {
                var reply = await Send(owner, request);
                if (!this || request.lease != token || Now >= deadline) return;
                if (reply?.lease != token) { Leave(owner, held); return; }
                if (reply.corrected && reply.correction != null) Snap(reply.correction);
                deadline = sent + 12;
                refresh = Now + (held == "driver" ? .25 : 4);
            }
            catch (Exception e)
            {
                if (!this || request.lease != token) return;
                if (e is ApiException error && error.Status is 401 or 403 or 409) Leave(owner, held);
                else refresh = Now + 1;
            }
            finally { renewing = false; }
        }

        internal void Leave(string character, string seat, Vector3? landing = null)
        {
            if (character != owner || seat != held || token == null) return;
            generation++;
            if (held == "driver") Command(default, false);
            Drop(owner, held, token, landing);
            token = held = owner = null;
            occupied = null;
            poll = 0;
        }

        async void Drop(string character, string seat, string key, Vector3? landing = null)
        {
            var exit = landing.HasValue ? new[] { landing.Value.x, landing.Value.y, landing.Value.z } : Array.Empty<float>();
            try { await Send(character, new SeatRequest { action="leave", seat=seat, lease=key, motion=exit }); }
            catch (Exception) { /* The server expires abandoned reservations. */ }
        }

        void OnDisable()
        {
            generation++;
            Leave(owner, held);
        }
    }
}
