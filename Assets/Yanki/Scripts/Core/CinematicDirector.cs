using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

namespace Yanki
{
    /// <summary>Menü, giriş ve son sahnelerinin kameralarını Cinemachine öncelikleriyle değiştirir.</summary>
    public class CinematicDirector : MonoBehaviour
    {
        [System.Serializable]
        public struct Shot
        {
            public CinemachineCamera cam;
            public Transform from, to;
            public float seconds;
        }

        [SerializeField] Shot menuShot;
        [SerializeField] Shot[] intro;
        [SerializeField] Shot[] ending;
        [Header("Son sahne")]
        [SerializeField] Transform beaconCenter;
        [SerializeField] RisingWater water;
        [SerializeField] DawnController dawn;
        [SerializeField] SubtitleSequence endingLines, farewellLines;
        [SerializeField] GameObject elif;
        [SerializeField] BoatArrival boat;
        [SerializeField] EndingView endingView;
        [SerializeField] LampPost[] lamps;

        Coroutine playing;

        void OnEnable() { GameEvents.StateChanged += OnState; GameEvents.BeaconLit += OnBeacon; }
        void OnDisable() { GameEvents.StateChanged -= OnState; GameEvents.BeaconLit -= OnBeacon; }

        void OnState(GameState s)
        {
            if (s == GameState.Menu) Play(new[] { menuShot }, true);
            else if (s == GameState.Intro) Play(intro, false);
            else if (s == GameState.Playing) StopAll();
        }

        void Play(Shot[] shots, bool loop)
        {
            StopAll();
            playing = StartCoroutine(Run(shots, loop));
        }

        void StopAll()
        {
            if (playing != null) StopCoroutine(playing);
            playing = null;
            foreach (var c in GetComponentsInChildren<CinemachineCamera>(true)) c.Priority = 0;
        }

        IEnumerator Run(Shot[] shots, bool loop)
        {
            do
            {
                foreach (var shot in shots) yield return RunShot(shot, loop);
            } while (loop);
        }

        IEnumerator RunShot(Shot shot, bool pingPong)
        {
            foreach (var c in GetComponentsInChildren<CinemachineCamera>(true)) c.Priority = 0;
            shot.cam.Priority = 50;
            for (float t = 0f; t < shot.seconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / shot.seconds);
                if (pingPong) k = Mathf.Sin(t / shot.seconds * Mathf.PI);
                shot.cam.transform.SetPositionAndRotation(Vector3.Lerp(shot.from.position, shot.to.position, k),
                                                          Quaternion.Slerp(shot.from.rotation, shot.to.rotation, k));
                yield return null;
            }
        }

        void OnBeacon()
        {
            GameManager.Instance.SetState(GameState.Ending);
            StopAll();
            StartCoroutine(Ending());
        }

        // Kuleye kadar kovalayan Suskunlar kendi yerlerine döner; veda Defne ile Elif baş başa geçer.
        static void SendVillagersHome()
        {
            foreach (var npc in NpcBrain.All)
            {
                if (npc is not SuskunBrain s) continue;
                if (Vector3.Distance(s.transform.position, PlayerStealth.Instance.transform.position) < 12f) s.ResetToStart();
                if (s.Mood != NpcMood.Peaceful) s.ComeHome(s.HomePosition, 6f);
            }
        }

        // Işık bütün gölü kaplar, köy son bir kez 1971'e döner; sonra sular kapanır ve gün doğar.
        IEnumerator Ending()
        {
            GameEvents.RaiseSubtitle(endingLines);
            Coroutine first = StartCoroutine(RunShot(ending[0], false));
            SendVillagersHome();
            yield return new WaitForSeconds(2.5f);
            MemoryField.Instance.AddSphere(beaconCenter, 230f, 13f);
            water.MoveTo(water.StartLevel, 9f);
            yield return first;
            yield return RunShot(ending[1], false);
            yield return RunShot(ending[2], false);
            GameEvents.RaiseSubtitle(farewellLines);
            MemoryField.Instance.Dissolve(11f);
            foreach (var l in lamps) l.FadeSun();
            water.MoveTo(water.FinalLevel, 12f);
            dawn.Play(14f);
            yield return RunShot(ending[3], false);
            elif.SetActive(false);
            boat.Arrive();
            Coroutine last = StartCoroutine(RunShot(ending[4], false));
            yield return new WaitForSeconds(7f);
            endingView.Show();
            yield return last;
        }
    }
}
