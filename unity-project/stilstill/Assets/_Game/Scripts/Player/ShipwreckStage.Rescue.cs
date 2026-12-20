using UnityEngine;
using static UnityEngine.Mathf;
using Beat = MistAndEcho.Shore.PrologueShipwreckSequence.Beat;

namespace MistAndEcho.Shore
{
    public sealed partial class ShipwreckStage
    {
        // PF_KeroseneLantern's bail is tilted. Swing the body about its wire, not its base.
        private static readonly Vector3 Bail = new(0, .410f, -.029f);
        private Transform lampContact;
        private Vector3 rescueStart, viewer;
        private float rescueYaw, patrolTime, stepPhase, stepWeight;

        internal void BeginRescue()
        {
            rescueStart = fisherman.localPosition;
            rescueYaw = fisherman.localEulerAngles.y;
            viewer = eye.transform.localPosition;
        }

        private static Vector3 Arc(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float u)
        {
            float v = 1 - u;
            return a * (v*v*v) + b * (3*v*v*u) + c * (3*v*u*u) + d * (u*u*u);
        }

        // Two tangent curves clear the upturned hull even when Rye never leaves the shingle.
        private Vector3 AroundStern(float r)
        {
            Vector3 corner = new(2.64f, 0, 4.08f);
            if (r <= 4)
            {
                float u = Clamp01((r - .45f) / 3.55f);
                return Arc(rescueStart, new(2.32f, 0, rescueStart.z), new(2.64f, 0, 4.87f),
                    corner, u*u*(2-u));
            }
            float v = Clamp01((r - 4) / 3.85f);
            Vector3 stop = new(viewer.x + .87f, 0, viewer.z + .295f);
            return Arc(corner, new(2.64f, 0, 3.23f), new(2.44f, 0, stop.z + .065f),
                stop, v * (1 + v - v*v));
        }

        private void AnimateRescue(Beat beat, float t, float time, float crawl, bool called, bool answered,
            ref float yaw, ref float pitch)
        {
            // An answer shortens the walk. Only the passive branch has a separate Around beat.
            float r = beat < Beat.Around ? 0 : beat == Beat.Around ? t :
                answered && beat == Beat.Found ? Min(10, t * 2.45f) : 10;
            float crouch = Ease(r, 7.12f, 9.34f);
            float release = Ease(r, 9.46f, 10);
            float found = beat == Beat.Name ? 10 : beat == Beat.Found ? t : 0;
            float reach = Ease(found, answered ? 3.36f : .32f, answered ? 4.78f : 2.08f)
                        - Ease(found, 6.15f, 8.44f);

            Vector3 feet;
            float facing;
            if (beat < Beat.Around)
            {
                if (beat is Beat.Lift or Beat.Approach or Beat.Call) patrolTime += Time.deltaTime;
                float pass = called ? (beat == Beat.Call ? Ease(t, .5f, 4.8f) : 1) : 0;
                // The lamp and its carrier pass left together. As Rye crawls, the man searches
                // back towards the stern and stops at the knock, out of sight of Rye himself.
                Vector3 patrol = new(2.06f - 2.26f * Ease(patrolTime, 0, 5.1f), 0, 5.53f + pass * .78f);
                float search=Max(0,patrolTime-5.1f);
                patrol.x -= .73f*(1-Cos(search*.66f));
                feet = Vector3.Lerp(patrol, new(1.27f, 0, 5.05f), crawl);
                float turnBack = .5f-.5f*Clamp(Sin(search*.66f)*4,-1,1);
                facing = Lerp(252+pass*27-168*turnBack*Ease(search,3.8f,4.7f),131,Ease(crawl,0,.43f));
            }
            else
            {
                feet = AroundStern(r);
                Vector3 direction = AroundStern(r + .43f) - AroundStern(r - .43f);
                float walkingYaw = Atan2(direction.x, direction.z) * Rad2Deg;
                facing = LerpAngle(rescueYaw, walkingYaw, Ease(r, .05f, 1.48f));
                facing = LerpAngle(facing, 247, Ease(r, 6.26f, 7.83f));

                // Follow the carrier rather than an independent light. Pan up to his face
                // after the offered hand has filled the foreground.
                Vector3 delta = feet - eye.transform.localPosition;
                float lookUp = Ease(found, 4.9f, 9);
                float turn = Ease(r, .53f, 4.32f);
                float follow = Atan2(delta.x, delta.z) * Rad2Deg;
                float aim = Lerp(-11, -25, Ease(r, 4, 7));
                aim = Lerp(aim, -3 - 45*lookUp, crouch);
                pitch = Lerp(pitch, aim, turn);
                yaw = Lerp(yaw, Lerp(follow, 61 + 12*lookUp, crouch), turn);
            }

            // Distance, not time, drives footfalls. Stopping at the sound settles both feet.
            float distance = time == 0 ? 0 : Vector3.Distance(feet, fisherman.localPosition);
            stepPhase += distance * PI / .445f;
            float speed = distance / Max(.0001f, Time.deltaTime);
            stepWeight = MoveTowards(stepWeight, Clamp01(speed / .55f), 4 * Time.deltaTime);
            float stride = (2/PI) * Asin(Sin(stepPhase)) * stepWeight;
            fisherman.SetLocalPositionAndRotation(feet, Quaternion.Euler(0, facing, 0));
            float sway = stepWeight * Sin(stepPhase - .4f);
            Vector3 hand = new(.345f, 1.494f - .248f*crawl + .026f*sway + .008f*Sin(2.1f*time), .425f);
            hand = Vector3.Lerp(hand, new(.347f, 1.05f + .023f*sway, .291f + .058f*stride), Ease(r, 4, 6.9f));
            // The first bank is fine gravel. The landing by the hull sits on a larger flint.
            float shingle = Lerp(.017f, .043f, crawl);
            hand = Vector3.Lerp(hand, new(.349f, Bail.y + shingle, .448f), crouch);
            lamp.localRotation = fisherman.localRotation * Quaternion.Euler(6*sway, 0, -4*stride);
            lamp.position = fisherman.TransformPoint(hand) - lamp.rotation * Bail;
            lampContact.localPosition = new(lamp.localPosition.x, .002f, lamp.localPosition.z);
            lampContact.localScale = new Vector3(.38f, .31f, 1) * Ease(crouch, .72f, 1);

            Vector3 grasp = lamp.TransformPoint(Bail) + .02f * (Vector3.up - fisherman.forward);
            Vector3 right = Vector3.Lerp(grasp, fisherman.TransformPoint(.33f, .68f, .26f), release);
            Vector3 left = Vector3.Lerp(new(-.305f, .8f, .113f - .105f*stride), new(-.295f, .64f, .424f), crouch);
            // Hold the offered hand in the scene as Rye raises his head.
            Quaternion offerFrame = beach.transform.rotation * Quaternion.Euler(-3, 61, 0);
            Vector3 offer = eye.transform.position + offerFrame * new Vector3(.048f, .056f, .361f);
            left = Vector3.Lerp(fisherman.TransformPoint(left), offer, reach) + Vector3.up*(.33f*reach*(1-reach));
            float attention = beat == Beat.Knocks ? Ease(t, .15f, 1.3f) : beat > Beat.Knocks ? 1 : 0;
            pose.Apply(0, 11 + 9*attention - crouch*17, 18*attention*(1-Ease(r,0,1.6f)), right, left, stride);
            pose.BeachFooting(crouch, stride, Cos(stepPhase)*stepWeight, right, left);
            Quaternion openPalm = offerFrame * Quaternion.Euler(20, 192, 142);
            pose.RescueGrip(1-release, reach, openPalm);
        }
    }

    internal sealed partial class FishermanPose
    {
        // Bend the hips over the knees while leaving the boots on the shingle.
        // The right boot rolls onto its toe and the left leg stays forward to take his weight.
        internal void BeachFooting(float crouch, float stride, float swing, Vector3 right, Vector3 left)
        {
            float strideAngle = 30*stride;
            float hipY = Lerp(.455f + .415f * Cos(strideAngle * Deg2Rad), .539f, crouch);
            hips.localPosition = new(.017f*swing, hipY, 0);
            hips.localRotation *= Quaternion.Euler(-35*crouch, 0, 0);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1 : 1;
                float lift = Max(0, side*swing);
                // Height of the knee above the loaded toe, measured on the two different
                // boots. Interpolating the thigh angle directly drives the feet below ground.
                float kneeY = i == 0 ? .455f + crouch*(.293f - .321f*crouch)
                                     : .455f + crouch*(.104f - .052f*crouch);
                float bendAtHip = Acos(Clamp((Lerp(.87f,.539f,crouch) - kneeY) / .415f, 0, 1)) * Rad2Deg;
                float thigh = (side*strideAngle + 32*lift)*(1-crouch) + bendAtHip;
                float shin = Lerp(-27*lift, i == 0 ? -70 : -24, crouch);
                var bend = Quaternion.Euler(thigh, -side*11*crouch, 0);
                upper[i].localRotation = Quaternion.Inverse(hips.localRotation) * bend;
                lower[i].localRotation = Quaternion.Euler(shin-thigh, 0, 0);
            }
            ReachArms(right, left, stride, 0);
        }
    }
}
