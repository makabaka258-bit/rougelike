using System;
using System.Collections;
using Apollo.Combat;
using UnityEditor;
using UnityEngine;
using static Apollo.Rooms.TwoRoomRun.Phase;

namespace Apollo.Rooms.Editor
{
    public static class RoomChecks
    {
        [MenuItem("Apollo/Check B01 in Play Mode")]
        public static void Run()
        {
            var run = UnityEngine.Object.FindAnyObjectByType<TwoRoomRun>();
            if (!Application.isPlaying || !run || !run.Combat)
                throw new InvalidOperationException("Play TwoRooms first.");
            run.StartCoroutine(Check(run));
        }

        sealed class Controls : ICombatInput
        {
            public CombatInput frame;
            public CombatInput Read(Camera camera, Vector3 origin) => frame;
        }

        static IEnumerator Check(TwoRoomRun run)
        {
            var room = run.Combat;
            var court = run.GetComponent<CourtView>();
            var controls = new Controls();
            var previous = room.InputSource;
            int checks = 0;
            void Expect(bool ok, string name)
            {
                if (!ok) throw new InvalidOperationException("B01 FAIL " + name);
                checks++;
            }
            void Clear()
            {
                foreach (var enemy in room.Enemies)
                    enemy.Damage(10000, Vector3.zero, contact: Contact.Hazard);
                room.ResolveIfDone();
            }
            void Replay(RoomRequest request) =>
                run.SendMessage("Settle", new CombatResult(request, 90), SendMessageOptions.RequireReceiver);

            try
            {
                room.InputSource = new TwoRoomRun.CourtInput(room, controls);
                run.Restart();
                yield return null;
                var cam = room.view;
                bool FloorVisible()
                {
                    var bounds = room.Current.bounds;
                    foreach (float x in new[] {bounds.xMin,bounds.xMax})
                    foreach (float z in new[] {bounds.yMin,bounds.yMax})
                    {
                        var p = cam.WorldToViewportPoint(new Vector3(x,0,z));
                        if (p.x<0 || p.x>1 || p.y<48f/720 || p.y>1-66f/720) return false;
                    }
                    return true;
                }
                Expect(FloorVisible(), "court clear of HUD");
                var origin = room.Player.transform.position;
                Vector3 ScreenStep(Vector3 direction)
                {
                    controls.frame = new CombatInput {move=direction};
                    var step = room.InputSource.Read(cam,origin).move;
                    return cam.WorldToViewportPoint(origin+step)-cam.WorldToViewportPoint(origin);
                }
                var up = ScreenStep(Vector3.forward);
                var right = ScreenStep(Vector3.right);
                Expect(cam.orthographic && Mathf.Abs(cam.transform.forward.y+.5f)<.001f, "oblique view");
                Expect(up.y>0 && Mathf.Abs(up.x)<.0001f, "W moves up");
                Expect(right.x>0 && Mathf.Abs(right.y)<.0001f, "D moves right");
                controls.frame = default;
                var aim = previous.Read(cam,origin).aim;
                room.AppliedKick = new Vector3(.13f,.21f,.17f);
                cam.transform.position += room.AppliedKick;
                Expect(Vector3.Distance(previous.Read(cam,origin).aim,aim)<.001f, "stable aim during shake");
                cam.transform.position -= room.AppliedKick;
                room.AppliedKick = Vector3.zero;
                var first = room.Current;
                Expect(!run.BossRoom && room.Enemies.Count==3 && room.Waiting, "entry");
                Expect(room.Player.transform.position == first.spawn && run.Coins==0, "spawn");
                Expect(court.Locked && !run.TryEnterGate(), "gate lock");
                Expect(room.Blocked(new Vector3(0,0,5),Vector3.forward*3), "solid gate");
                Replay(first);
                Expect(run.State==Fighting && run.Coins==0, "premature result");
                room.Enemies[0].Damage(10000,Vector3.zero);
                room.ResolveIfDone();
                Expect(!room.Finished && court.Locked, "partial clear");
                room.Player.Hit(14);
                Clear();
                Expect(!court.Locked && run.State==GateOpen && run.Coins==20, "clear");
                Expect(!room.Blocked(new Vector3(0,0,5),Vector3.forward*3), "open passage");
                Replay(first);
                Expect(run.Coins==20 && !run.TryEnterGate(), "duplicate reward and distant exit");
                controls.frame = new CombatInput { move=Vector3.forward+Vector3.right, aim=Vector3.forward };
                float timeout=Time.realtimeSinceStartup+8;
                while (!run.AtGate && Time.realtimeSinceStartup<timeout) yield return null;
                Expect(run.AtGate, $"walk to exit after clear at {room.Player.transform.position}, dt={Time.deltaTime}, state={run.State}");
                controls.frame = new CombatInput { interact=true };
                yield return null;
                controls.frame = default;
                var boss = room.Current;
                Expect(run.BossRoom && room.Duel!=null && room.Duel.Boss.HasEcho, "enter Poseidon");
                yield return null;
                Expect(FloorVisible(), "boss arena clear of HUD");
                Expect(boss.settlementId!=first.settlementId && boss.runId==first.runId, "visit identity");
                Expect(room.Player.Life==86 && run.Coins==20 && !run.TryEnterGate(), "carry over");
                Replay(first);
                Expect(run.State==Fighting && run.Coins==20, "stale result");
                room.Player.Hit(500);
                room.ResolveIfDone();
                Expect(run.State==Fallen && run.Coins==20, "boss death no reward");
                yield return new WaitForSecondsRealtime(1.7f);
                Expect(!run.BossRoom && run.State==Fighting && room.Current.runId!=first.runId, "auto restart");
                Expect(court.Locked && run.Coins==0 && room.Player.Life==100, "reset");
                Replay(first);
                Expect(run.State==Fighting && run.Coins==0, "previous run");
                Clear();
                room.Player.transform.position = new Vector3(0,0,6);
                Expect(run.TryEnterGate(), "enter again");
                Clear();
                Replay(room.Current);
                Expect(run.State==Complete && run.Coins==80, "single victory");
                run.Restart();
                room.Player.Hit(500);
                room.ResolveIfDone();
                Expect(run.State==Fallen && run.Coins==0 && court.Locked, "first room death");
                yield return new WaitForSecondsRealtime(1.7f);
                Expect(run.State==Fighting && room.Player.Life==100 && room.Enemies.Count==3, "first room reset");
                Debug.Log("B01 PASS " + checks + " checks");
            }
            finally
            {
                room.InputSource = previous;
                run.Restart();
            }
        }
    }
}
