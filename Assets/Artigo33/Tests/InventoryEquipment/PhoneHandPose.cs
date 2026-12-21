using UnityEngine;

namespace Artigo33.Tests.InventoryEquipment
{
    public sealed partial class PhoneInventoryTest
    {
        [System.Serializable]
        sealed class HandSettings
        {
            [Range(-5, 24)] public float wristTilt = 14;
            [Range(0, 1)] public float thumb = .76f;
            [Range(0, 1)] public float index = .78f;
            [Range(0, 1)] public float middle = .73f;
            [Range(0, 1)] public float ring = .61f;
            [Range(0, 1)] public float little = .52f;
            public Vector3 thumbOffset;
            public bool manualProximal, manualIntermediate;
            public Vector3 proximalEuler, intermediateEuler;
            public bool manualThumb;
            public Vector3 thumbLocalEuler;
            [Range(0, 1)] public float ik = 1;
            [Range(0, .25f)] public float smoothing = .085f;
            public bool touch = true;
            [Range(.65f,2)] public float approachSpeed = 1;
            [Range(.025f,.14f)] public float holdSeconds = .06f;
            [Range(.65f,2)] public float returnSpeed = 1;
            [Range(.006f,.016f)] public float clearance = .009f;
            [Range(0,1)] public float touchIK = 1;
            [Range(0,1)] public float easing = .85f;
            public bool sound = true;
            [Range(0,1)] public float volume = .18f;
        }

        [SerializeField] HandSettings pose = new();
        public Transform LeftThumbTip => joints[2];
        public Transform LeftThumbBone(int index) => joints[index];

        void ApplyThumbRotations()
        {
            for (int i = 0; i < 3; i++)
            {
                var bone = joints[i];
                if (!bone) continue;
                if (i == 0 && pose.manualProximal) bone.localRotation = Quaternion.Euler(pose.proximalEuler);
                if (i == 1 && pose.manualIntermediate) bone.localRotation = Quaternion.Euler(pose.intermediateEuler);
                if (i == 2 && pose.manualThumb) bone.localRotation = Quaternion.Euler(pose.thumbLocalEuler);
#if UNITY_EDITOR
                lastThumbRotation[i] = bone.localRotation;
#endif
            }
        }

#if UNITY_EDITOR
        readonly Quaternion[] lastThumbRotation = new Quaternion[3];
        void CaptureThumbEdit()
        {
            if (!IsOpen || !fitted) return;
            for (int i = 0; i < 3; i++)
            {
                var bone = joints[i];
                if (!bone || bone.localRotation == lastThumbRotation[i]) continue;
                var angles = bone.localEulerAngles;
                switch (i)
                {
                    case 0: pose.proximalEuler = angles; pose.manualProximal = true; break;
                    case 1: pose.intermediateEuler = angles; pose.manualIntermediate = true; break;
                    case 2: pose.thumbLocalEuler = angles; pose.manualThumb = true; break;
                }
                lastThumbRotation[i] = bone.localRotation;
            }
        }
#endif
        public bool TouchEnabled { get => pose.touch; set => pose.touch = value; }
        bool anchorReady;
        Vector3 anchorLocal;

        Vector3 SmoothedAnchor(Transform rig, Vector3 target)
        {
            // Filter head bob relative to the player, without lagging behind locomotion.
            var local = rig.InverseTransformPoint(target);
            float alpha = !anchorReady || pose.smoothing <= 0 ? 1 :
                1 - Mathf.Exp(-Time.deltaTime / pose.smoothing);
            anchorLocal = Vector3.Lerp(anchorLocal, local, alpha);
            anchorReady = true;
            return rig.TransformPoint(anchorLocal);
        }

        void ShapeFinger(int i, Vector3 start, Vector3 segment, Quaternion inverse)
        {
            int link = i % 3;
            int digit = i / 3;
            float curl = digit switch
            {
                0 => pose.thumb, 1 => pose.index, 2 => pose.middle,
                3 => pose.ring, _ => pose.little
            };
            // Positions in metres in the glass frame, allowing for the glove pads.
            Vector3 goal;
            if (digit == 0)
            {
                goal = link switch
                {
                    0 => new Vector3(-.055f,-.019f,.018f),
                    1 => new Vector3(-.047f,.003f,-.006f),
                    _ => new Vector3(-.047f + .005f * curl,.039f - .017f * curl,-.002f)
                };
                goal += pose.thumbOffset;
                goal.x = Mathf.Min(goal.x, -.043f);
            }
            else
            {
                float rise = digit switch { 1 => .008f, 2 => .006f, 3 => .003f, _ => -.002f };
                float back = .023f - .006f * curl;
                // The short little finger supports the lower back. Longer fingers
                // begin their bend only when the next joint clears the right edge.
                if (digit == 4 && link == 2)
                    goal = new Vector3(.046f,start.y + .001f,.017f - .009f*curl);
                else if (link == 0 || start.x < .016f || digit == 4)
                    goal = new Vector3(.043f, start.y + rise, back);
                else if (link == 1)
                    goal = new Vector3(.046f, start.y + rise*.6f,
                        Mathf.Lerp(back, .002f, Mathf.InverseLerp(.016f,.030f,start.x) * curl));
                else
                    goal = new Vector3(.055f - .014f * curl, start.y + rise*.5f, -.016f * curl);
            }
            Vector3 direction = (goal - start).normalized;
            float length = segment.magnitude;
            // Keep the pad behind the case until it reaches the rim.
            if (digit > 0 && start.x < .036f && start.z >= .015f && direction.z < 0)
            {
                float along = Mathf.Min(length, (.036f-start.x)/Mathf.Max(.001f,direction.x));
                float slope = (start.z-.015f)/Mathf.Max(.001f,along);
                if (direction.z < -slope)
                    direction = new Vector3(direction.x,direction.y,-slope).normalized;
            }
            // Bound flexion relative to the previous phalanx, not the curled animation.
            if (link > 0)
            {
                var previous = inverse * (joints[i].position - joints[i-1].position).normalized;
                direction = Vector3.RotateTowards(previous,direction,(link==1?85:75)*Mathf.Deg2Rad,0);
            }
            joints[i].rotation = Quaternion.FromToRotation(segment,screen.rotation*direction)*joints[i].rotation;
        }

        ShoulderPose.Chain freeArm;
        Quaternion freeUpper, freeLower, freeWrist;
        bool freeApplied, touching;
        float elapsed, approachTime, releaseTime, returnTime, weight, initialWeight, releaseWeight;
        Vector3 contact, fromContact, activeContact;
        bool contacted;
        float TapVolume => pose.sound ? pose.volume : 0;

        void BeginTouch(Vector3 point)
        {
            if (!pose.touch || pose.touchIK <= 0 || equipment.HandOccupied || !freeArm.Valid ||
                !joints[18] || !joints[19] || !joints[20] || !tips[20] || !joints[27])
            {
                shell.Contact(TapVolume);
                return;
            }
            // Store metres in the glass frame. A new press during withdrawal
            // reuses the current arm pose instead of scheduling another gesture.
            contact = Quaternion.Inverse(screen.rotation) * (point - screen.position);
            contact.z = -Mathf.Max(.006f,pose.clearance);
            initialWeight = touching ? weight : 0;
            releaseWeight = 1;
            fromContact = touching ? activeContact : contact;
            activeContact = fromContact;
            approachTime = Mathf.Lerp(.19f,.105f,initialWeight) / Mathf.Max(.65f,pose.approachSpeed);
            releaseTime = approachTime + Mathf.Max(.025f,pose.holdSeconds);
            returnTime = .23f / Mathf.Max(.65f,pose.returnSpeed);
            contacted = false;
            touching = true;
            elapsed = 0;
        }

        void Withdraw()
        {
            if (!touching || elapsed >= releaseTime) return;
            contact = activeContact;
            contacted = true;
            // Preserve the current bend when Esc interrupts the approach.
            releaseTime = elapsed;
            releaseWeight = weight;
            returnTime *= Mathf.Max(.35f,weight);
        }

        void RestoreFreeArm()
        {
            if (freeApplied && freeArm.Valid)
            {
                freeArm.upper.localRotation = freeUpper;
                freeArm.lower.localRotation = freeLower;
                freeArm.wrist.localRotation = freeWrist;
            }
            freeApplied = false;
        }

        void UpdateTouch()
        {
            if (!touching) return;
            if (!IsOpen || !pose.touch || equipment.HandOccupied)
            {
                if (IsOpen && !contacted) shell.Contact(TapVolume);
                Withdraw();
            }
            elapsed += Time.deltaTime;
            if (elapsed >= releaseTime + returnTime)
            {
                if (!contacted && IsOpen) shell.Contact(TapVolume);
                touching = false;
                return;
            }
            float Ease(float u) => Mathf.Lerp(u,Mathf.SmoothStep(0,1,u),pose.easing);
            if (elapsed < releaseTime || !contacted)
            {
                float progress = Ease(Mathf.Clamp01(elapsed/approachTime));
                activeContact = Vector3.Lerp(fromContact,contact,progress);
                activeContact.z -= .015f * initialWeight * 4*progress*(1-progress);
                weight = Mathf.Lerp(initialWeight,1,progress);
            }
            else
            {
                weight = releaseWeight * (1-Ease((elapsed-releaseTime)/returnTime));
            }
            float t = weight * pose.touchIK;
            var wrist = freeArm.wrist;
            freeUpper = freeArm.upper.localRotation;
            freeLower = freeArm.lower.localRotation;
            freeWrist = wrist.localRotation;
            freeApplied = true;
            var baseToIndex = joints[18].position - wrist.position;
            var spread = joints[18].position - joints[27].position;
            var palm = Quaternion.LookRotation(baseToIndex, spread);
            var approach = screen.rotation * new Vector3(-.72f,.36f,.60f).normalized;
            var handAim = screen.rotation * new Vector3(-.72f,.52f,.44f).normalized;
            var rotation = Quaternion.LookRotation(handAim,screen.up) * Quaternion.Inverse(palm) * wrist.rotation;
            float reach = 0;
            for (int i=18;i<=20;i++) reach += Vector3.Distance(joints[i].position,tips[i].position);
            Vector3 target = screen.position + screen.rotation * activeContact -
                approach * reach - handAim * baseToIndex.magnitude;
            // Approach from below the right edge, on the viewer side of the glass.
            float arc = 4*t*(1-t);
            var path = Vector3.Lerp(wrist.position,target,t) +
                (screen.right*.032f - screen.forward*.069f)*arc;
            freeArm.Apply(path, character.transform.right - character.transform.up,
                Quaternion.Slerp(wrist.rotation, rotation, t), Mathf.SmoothStep(0,1,t*3));
            for (int i=18;i<=20;i++)
            {
                var delta = Quaternion.FromToRotation(tips[i].position-joints[i].position,approach);
                joints[i].rotation = Quaternion.Slerp(Quaternion.identity,delta,t) * joints[i].rotation;
            }
            // Correct residual depth after the reach limit and joint interpolation.
            // Translate the whole chain rather than bending the fingertip backwards.
            Vector3 tip = Quaternion.Inverse(screen.rotation)*(tips[20].position-screen.position);
            float excess = tip.z + Mathf.Max(.006f,pose.clearance);
            if (excess > .0001f && Mathf.Abs(tip.x)<.045f && Mathf.Abs(tip.y)<.082f)
                freeArm.Apply(wrist.position-screen.forward*excess,
                    character.transform.right-character.transform.up,wrist.rotation,1);
            if (!contacted && elapsed >= approachTime)
            {
                contacted = true;
                shell.Contact(TapVolume);
            }
        }
    }
}
