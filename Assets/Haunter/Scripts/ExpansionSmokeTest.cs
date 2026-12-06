using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.AI;

namespace Haunter
{
    /// <summary>Opt-in campaign checks using real physics, audio events and navigation.</summary>
    public sealed class ExpansionSmokeTest : MonoBehaviour
    {
        [Serializable] sealed class Report { public string[] passed, failed, errors, fixtures; }

        readonly List<string> passed = new List<string>();
        readonly List<string> failed = new List<string>();
        readonly List<string> errors = new List<string>();
        readonly List<string> fixtures = new List<string>();
        readonly List<NoiseEvent> impacts = new List<NoiseEvent>();
        readonly List<NoiseEvent> reflections = new List<NoiseEvent>();
        bool finished;
        float startedAt;
        int collapseSounds;
        GameSession game;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Launch()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (!BrowserBridge.ExpansionSmokeRequested) return;
#else
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-haunterExpansionSmoke") < 0) return;
#endif
            if (FindFirstObjectByType<ExpansionSmokeTest>()) return;
            var host = new GameObject("Expansion verification");
            DontDestroyOnLoad(host);
            host.AddComponent<ExpansionSmokeTest>();
        }

        void Awake()
        {
            startedAt = Time.realtimeSinceStartup;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            Application.logMessageReceived += Log;
            NoiseSystem.Emitted += OnEmission;
            NoiseSystem.Heard += OnHearing;
        }

        void Update()
        {
            if (finished || Time.realtimeSinceStartup - startedAt < 210f) return;
            Check(false, "Expansion integration run completed before the real-time deadline");
            Finish();
        }

        void Log(string message, string stackTrace, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)
                errors.Add(message + "\n" + stackTrace);
        }

        void OnEmission(NoiseEvent noise)
        {
            if (noise.Kind == NoiseKind.Collapse) collapseSounds++;
            if (noise.Kind == NoiseKind.Impact) impacts.Add(noise);
        }

        void OnHearing(NoiseEvent noise)
        {
            if (noise.IsReflection) reflections.Add(noise);
        }

        IEnumerator Start()
        {
            yield return null;
            game = GameSession.Instance;
            if (!Check(game && game.Player && game.Creature && game.Campaign && game.Exit,
                "Archive and expansion services initialized")) { Finish(); yield break; }
            game.Player.AcceptInput = false;
            game.Begin(true);
            fixtures.Add("Skipped the separate guided-opening suite and staged the player beside the archive exit.");
            game.Creature.CatchSuppressed = true;
            game.Player.EnterLevel(game.Exit.position);
            yield return WaitFor(() => game.State == SessionState.Transitioning, 2f);
            Check(game.State == SessionState.Transitioning && game.CompletedLevel == 1 && game.LoadingLevel == 2 && Time.timeScale == 0,
                "The live archive exit shows the cleared level and freezes the world while the courtyard loads");
            yield return WaitFor(() => game.LevelNumber == 2 && game.State == SessionState.Playing, 3f);
            if (!Check(game.LevelNumber == 2 && game.State == SessionState.Playing,
                "Real archive exit trigger enters the courtyard")) { Finish(); yield break; }

            yield return TestCourtyard();
            if (game.LevelNumber != 3) { Finish(); yield break; }
            yield return TestBallroom();
            if (game.LevelNumber != 4) { Finish(); yield break; }
            yield return TestMaze();
            if (game.LevelNumber == 5) yield return TestQuietRoom();
            if (game.LevelNumber == 6) yield return TestMuffledHall();
            Finish();
        }

        IEnumerator TestCourtyard()
        {
            var room = game.Campaign.Room;
            var listener = game.Creature;
            Vector3 crossingFrom = room.CollapsePosition + new Vector3(0, .8f, -2.4f);
            Vector3 crossingTo = room.CollapsePosition + new Vector3(0, .8f, .82f);
            Check(!Physics.Linecast(crossingFrom, crossingTo, 1, QueryTriggerInteraction.Ignore), "Lower crossing begins open");
            Check(room.NavMeshReady && listener.Role == ListenerRole.Roamer, "Courtyard has a navigation mesh and a roaming listener");

            yield return new WaitForSeconds(3.7f);
            Check(game.Campaign.IntroStage == "Crossing" && collapseSounds == 0,
                "Waiting beside the archive does not start the courtyard collapse");
            yield return WalkPath(room.CrossingLookout, false, 8f);
            Check(room.HasReachedCrossing(game.Player.transform.position) && game.Campaign.IntroStage == "Collapse"
                && !Physics.Linecast(crossingFrom, crossingTo, 1, QueryTriggerInteraction.Ignore),
                "Walking halfway across the courtyard begins the visible fall before the lower entry is blocked");
            float observedFall = Time.time;
            yield return WaitFor(() => game.Campaign.CrossingCollapsed, 4f);
            Check(game.Campaign.CrossingCollapsed && collapseSounds == 1 && NoiseSystem.Instance.ActivePulseCount > 0
                && Time.time - observedFall >= 2f,
                "The structure falls over several seconds before one crash event sends an echo");
            Check(Physics.Linecast(crossingFrom, crossingTo, 1, QueryTriggerInteraction.Ignore),
                "Fallen masonry physically closes the lower crossing");
            Check(room.NavMeshReady && FindPath(room.Spawn, room.Exit.position, out _), "Rebaked courtyard retains a complete upstairs route");

            yield return WaitFor(() => listener.IsCommittedToDistraction, 3f);
            Check(listener.IsCommittedToDistraction && listener.DistractionTimeRemaining == 0f,
                "Scripted charge approaches the crash before starting its inspection");
            yield return WaitFor(() => listener.IsLingeringAtDistraction, 14f);
            if (Check(listener.IsLingeringAtDistraction && listener.DistractionTimeRemaining >= 4.75f,
                "Crash inspection begins near its destination with the full five seconds"))
            {
                float arrived = Time.time;
                int pawsteps = listener.TotalPawsteps;
                Vector3 accepted = listener.TargetPosition;
                NoiseSystem.Emit(listener.transform.position + Vector3.right * 2f, 1.5f, NoiseKind.Impact);
                yield return new WaitForSeconds(4.35f);
                Check(listener.IsLingeringAtDistraction && listener.TargetPosition == accepted && listener.TotalPawsteps > pawsteps,
                    "Later sounds cannot redirect the inspecting creature, which continues to make paw sounds");
                yield return WaitFor(() => !listener.IsCommittedToDistraction, 1.7f);
                Check(!listener.IsCommittedToDistraction && Mathf.Abs(Time.time - arrived - 5f) < .3f,
                    "The courtyard investigation lasts five full game seconds after arrival");
                yield return WaitFor(() => listener.BehaviorName == "Patrolling", 9f);
                Check(listener.BehaviorName == "Patrolling" && listener.PatrolWaypointIndex >= 0 && NearPatrol(listener, room.Patrol),
                    "Courtyard creature physically returns to its authored route and resumes patrol");
            }

            fixtures.Add("Walked from the archive door to the halfway trigger, then crouched back to the side stairs and the live upstairs exit.");
            if (game.State == SessionState.Playing && FindPath(game.Player.transform.position, room.UpstairsApproach, out _))
            {
                Vector3 collapseLookout = game.Player.transform.position;
                yield return WalkPath(room.UpstairsApproach, true, 14f);
                Check(Vector3.Distance(game.Player.transform.position, room.UpstairsApproach) < .6f
                    && collapseLookout.z - game.Player.transform.position.z > 4f,
                    "The player can backtrack from the crash through the yard and reach the side stairs");
                yield return WalkPath(room.Exit.position, true, 24f);
            }
            yield return WaitFor(() => game.LevelNumber == 3 && game.State == SessionState.Playing, 3f);
            Check(game.LevelNumber == 3, "Crouching up the alternate route reaches the ballroom through its live exit");
        }

        IEnumerator TestBallroom()
        {
            var room = game.Campaign.Room;
            var listener = game.Creature;
            Vector3 probe = room.Spawn + Vector3.up * 1.3f;
            var directions = Vector3.back;
            bool hasWall = Physics.Raycast(probe, directions, out var wall, 4f, 1, QueryTriggerInteraction.Ignore);
            bool hasRoute = FindPath(room.Spawn, room.Exit.position, out var originalRoute);
            Check(room.QuietZones.Length > 0 && hasRoute && hasWall, "Ballroom has a walkable exit route, fixed walls and quiet spaces");
            bool tableBlocksCenter = Physics.Raycast(room.Spawn + Vector3.up * .65f, Vector3.forward,
                out var table, 5f, 1, QueryTriggerInteraction.Ignore) && table.collider.name == "Entrance service table";
            Check(tableBlocksCenter && hasRoute && originalRoute.corners.Length > 2,
                "Solid ballroom furniture interrupts the center lane and leaves a route around it");
            game.Player.TapCane();
            float clearLoad = NoiseSystem.Instance.AcousticLoad;
            Check(clearLoad < .5f && NoiseSystem.Instance.ActivePulseCount > 0, "One cane tap reveals the room at low acoustic load");
            yield return WaitFor(() => game.Campaign.HintHeading == "ECHOES OVERLAP" &&
                NoiseSystem.Instance.AcousticLoad > .85f, 5f);
            Check(game.Campaign.HintHeading == "ECHOES OVERLAP" && NoiseSystem.Instance.AcousticLoad > .85f,
                "The playable ballroom entry demonstrates clear and overlapping echoes");
            yield return WaitFor(() => game.Campaign.HintHeading == "LET THE ECHOES FADE", 4f);
            Check(game.Campaign.HintHeading == "LET THE ECHOES FADE" && NoiseSystem.Instance.AcousticLoad < .73f,
                "The demonstration fades while the ballroom creature keeps patrolling");

            fixtures.Add("Staged the listener at its authored ballroom spawn and injected cane-strength events beside the north-west column.");
            // The entry lesson lets the patrol reach different locations depending on frame
            // timing. Use a fixed, walkable reflecting surface for the separate hearing check.
            var agent = listener.GetComponent<NavMeshAgent>();
            if (!Check(NavMesh.SamplePosition(room.CreatureSpawn, out var stage, 1.2f, NavMesh.AllAreas)
                && agent.Warp(stage.position), "The ballroom hearing fixture starts on the authored patrol route")) yield break;
            Vector3 origin = listener.transform.position + new Vector3(1.8f, .15f, -.8f);
            for (int i = 0; i < 5; ++i) NoiseSystem.Emit(origin, 1.35f, NoiseKind.Cane);
            Check(NoiseSystem.Instance.AcousticLoad > .75f, "Overlapping real acoustic events raise the bounded interference load");
            yield return WaitFor(() => listener.LastHeardReflection, 2.9f);
            Check(reflections.Exists(noise => noise.EventId > 0 && Vector3.Distance(noise.Position, noise.OriginalPosition) > .2f),
                "A delayed reflection has its own apparent position and keeps its parent event ID");
            Check(listener.LastHeardReflection && Vector3.Distance(listener.LastHeardPosition, listener.LastHeardOrigin) > .2f
                && listener.HearingConfidence < .75f, "Ballroom creature accepts an uncertain apparent location rather than the physical source");
            bool stillHasWall = Physics.Raycast(probe, directions, out var afterWall, 4f, 1, QueryTriggerInteraction.Ignore);
            bool stillHasRoute = FindPath(room.Spawn, room.Exit.position, out var distortedRoute);
            Check(hasWall && stillHasWall && afterWall.collider == wall.collider && Mathf.Abs(afterWall.distance - wall.distance) < .001f,
                "Acoustic interference leaves the probed collision surface unchanged");
            Check(hasRoute && stillHasRoute && SamePath(originalRoute, distortedRoute), "The same fixed navigation route survives maximum interference");
            bool savedReduction = game.ReducedDistortion;
            if (!savedReduction) game.ToggleDistortion();
            yield return null;
            Check(game.ReducedDistortion && Shader.GetGlobalFloat("_HaunterInterference") <= NoiseSystem.Instance.AcousticLoad * .24f,
                "Reduced distortion lowers visual interference without changing the acoustic load");
            if (!savedReduction) game.ToggleDistortion();

            if (room.QuietZones.Length > 0)
            {
                listener.TutorialHold = true;
                Vector3 center = room.QuietZones[0].center;
                center.y = room.Spawn.y;
                game.Player.EnterLevel(center);
                float loaded = NoiseSystem.Instance.AcousticLoad;
                yield return new WaitForSeconds(1f);
                Check(game.Campaign.Quiet && NoiseSystem.Instance.AcousticLoad + .22f < loaded,
                    "Resting in a quiet alcove dissipates interference");
                listener.TutorialHold = false;
            }

            fixtures.Add("Staged beside the ballroom's rear walkway, then physically crossed its exit trigger.");
            if (game.State == SessionState.Playing)
            {
                game.Player.EnterLevel(room.Exit.position + Vector3.back * 1.75f);
                yield return WalkPath(room.Exit.position, true, 6f);
                yield return WaitFor(() => game.LevelNumber == 4 && game.State == SessionState.Playing, 4f);
            }
            Check(game.LevelNumber == 4, "Real ballroom exit trigger reaches the two-creature maze");
        }

        IEnumerator TestMaze()
        {
            var room = game.Campaign.Room;
            var guard = game.Creature;
            var roamer = game.Campaign.SecondCreature;
            if (!Check(guard && roamer && guard.Role == ListenerRole.ExitGuard && roamer.Role == ListenerRole.Roamer,
                "Maze has an exit guard and a separate patrol creature")) yield break;
            var overview = room.MazeOverview;
            if (!Check(overview, "Maze creates an overhead scan from the loaded room")) yield break;
            yield return WaitFor(() => overview.Active, 2f);
            Check(overview.Active && Time.timeScale == 0f, "Maze entry plays the overhead scan before play resumes");
            yield return null;
            Vector3 entry = game.Player.transform.position;
            Vector3 restingRoamer = roamer.transform.position;
            yield return new WaitForSecondsRealtime(.2f);
            Check(Vector3.Distance(entry, game.Player.transform.position) < .02f
                && Vector3.Distance(restingRoamer, roamer.transform.position) < .02f,
                "Both the player and roamer stay still during the opening scan");
            yield return WaitFor(() => !overview.Active, 2f);
            Check(!overview.Active && Time.timeScale > 0f, "The scan returns to live play on its own");
            Check(Vector3.Distance(entry, restingRoamer) >= 15f
                && Array.TrueForAll(room.Patrol, point => Vector3.Distance(entry, point) >= 14f),
                "The roamer and every patrol waypoint start clear of the entrance");
            Check(overview.TryOpen(), "The maze scan can be replayed during play");
            yield return WaitFor(() => !overview.Active, 2f);
            Check(FindPath(room.Spawn, room.FinalStaging, out _) && FindPath(room.FinalStaging, room.Exit.position, out _),
                "Maze lanes connect the spawn, throw area and exit door");

            fixtures.Add("Staged at the authored paired-throw mark. Both authored props are picked up within normal reach and released at normal throw speed. The escape uses real walking with both catches active.");
            game.Player.EnterLevel(room.FinalStaging);
            yield return null;
            var first = NearestProp(room, null);
            var second = NearestProp(room, first);
            if (!Check(first && second, "Two independent authored pickups are within normal reach of the staging mark")) yield break;

            if (!Check(ThrowToward(first, room.PrimaryLure), "Player releases one real prop toward the west lure")) yield break;
            yield return WaitFor(() => ImpactFrom(first).EventId > 0, 3f);
            NoiseEvent westImpact = ImpactFrom(first);
            int westId = westImpact.EventId;
            LogLure("west", westImpact, guard, roamer);
            bool oneClaim = westId > 0 && roamer.ClaimedNoiseEventId == westId && guard.ClaimedNoiseEventId == 0;
            Check(oneClaim, "The west prop's physical impact is claimed by just the roaming creature");
            if (!oneClaim) yield break;

            NoiseSystem.Emit(room.SecondaryLure, 1.5f, NoiseKind.Impact, first.gameObject, westId);
            Check(guard.ClaimedNoiseEventId == 0 && roamer.ClaimedNoiseEventId == westId,
                "An audible replay with the first throw's ID cannot claim the exit guard");

            if (!Check(ThrowToward(second, room.SecondaryLure), "Player releases a second real prop toward the east lure")) yield break;
            yield return WaitFor(() => ImpactFrom(second).EventId > 0, 3f);
            NoiseEvent eastImpact = ImpactFrom(second);
            int eastId = eastImpact.EventId;
            LogLure("east", eastImpact, guard, roamer);
            Check(eastId > 0 && eastId != westId && guard.ClaimedNoiseEventId == eastId && roamer.ClaimedNoiseEventId == westId,
                "Two distinct throw events can occupy the guard and roamer simultaneously");
            yield return WaitFor(() => guard.IsLingeringAtDistraction && roamer.IsLingeringAtDistraction, 4f);
            float overlap = Mathf.Min(guard.DistractionTimeRemaining, roamer.DistractionTimeRemaining);
            Check(overlap > 2f, "Both monsters have a measurable overlapping investigation window");
            Debug.Log("HAUNTER_EXPANSION_OVERLAP " + overlap.ToString("F2") + " seconds");
            float departed = Time.time;
            yield return WalkPath(room.Exit.position, false, 5f);
            Check(game.State == SessionState.Transitioning && game.CompletedLevel == 4 && game.LoadingLevel == 5
                && Time.time - departed < overlap,
                "Clearing the maze while both creatures investigate opens the transition to the quiet room");
            yield return WaitFor(() => game.LevelNumber == 5 && game.State == SessionState.Playing, 3f);
            Check(game.LevelNumber == 5 && game.State == SessionState.Playing,
                "The live maze exit enters the quiet room");
        }

        IEnumerator TestQuietRoom()
        {
            var room = game.Campaign.Room;
            var intro = game.Campaign.QuietRoomIntro;
            var player = game.Player;
            var noise = NoiseSystem.Instance;
            var obstacles = room.GetComponentsInChildren<TouchableSurface>();
            if (!Check(intro && intro.Phase == QuietRoomIntroduction.Step.AwaitingCane && obstacles.Length > 1
                && game.Creature.Role == ListenerRole.ExitGuard && !game.Campaign.SecondCreature
                && FindPath(room.Spawn, room.Exit.position, out _),
                "Quiet room opens from a walkable entrance with hidden obstacles and one exit guard")) yield break;

            int beforeTap = noise.EmittedCount;
            player.TapCane();
            Check(intro.Phase == QuietRoomIntroduction.Step.Searching && noise.EmittedCount == beforeTap + 1
                && noise.ActivePulseCount > 0 && Array.TrueForAll(obstacles, HiddenSurface),
                "A real cane pulse starts the quiet room lesson and leaves the obstacles hidden");
            Check(!player.FeelAhead() && noise.EmittedCount == beforeTap + 1,
                "A reach from the room entrance finds no surface and produces no noise");

            Vector3 start = player.transform.position;
            float deadline = Time.time + 4f;
            while (game.State == SessionState.Playing && intro.Phase == QuietRoomIntroduction.Step.Searching
                && Time.time < deadline)
            {
                player.ApplyMovement(Vector2.up, false, false);
                yield return null;
            }
            if (!Check(intro.Phase == QuietRoomIntroduction.Step.Bumped && player.transform.position.z - start.z > 2f
                && Array.TrueForAll(obstacles, HiddenSurface),
                "Walking forward physically hits the invisible cabinet and raises the touch prompt")) yield break;

            Vector3 contact = player.transform.position;
            player.ApplyMovement(Vector2.up, false, false);
            Check(player.transform.position.z - contact.z < .04f,
                "The hidden cabinet still blocks forward movement");

            int emitted = noise.EmittedCount, pulses = noise.ActivePulseCount, sounds = game.SoundsMade;
            bool felt = player.FeelAhead();
            var revealed = Array.Find(obstacles, surface => surface.IsRevealed);
            Check(felt && revealed && player.TactileTarget == revealed.gameObject.name && player.IsReaching
                && intro.Phase == QuietRoomIntroduction.Step.Felt
                && Array.TrueForAll(obstacles, surface => surface == revealed || HiddenSurface(surface)),
                "Reaching after the bump reveals only the contacted cabinet and completes the lesson");
            Check(noise.EmittedCount == emitted && noise.ActivePulseCount == pulses && game.SoundsMade == sounds,
                "Fingertip contact produces no echo, sound event or noise on the HUD");
            if (!revealed) yield break;
            var patch = new MaterialPropertyBlock();
            var renderer = revealed.GetComponentInChildren<Renderer>();
            renderer.GetPropertyBlock(patch);
            float radius = patch.GetVector("_PatchCenter").w;
            Check(renderer.enabled && radius > 0f && radius < .8f,
                "The fabric outline is restricted to a small patch around the contact point");
            yield return WaitFor(() => !revealed.IsRevealed && !player.IsReaching, 2f);
            Check(HiddenSurface(revealed) && player.TactileTarget == "" && !player.IsReaching,
                "The local touch outline and hand fade back into darkness on their own");

            fixtures.Add("Staged on the Quiet Room's rear walkway with capture suppressed, then walked through its live exit.");
            game.Creature.CatchSuppressed = true;
            player.EnterLevel(room.Exit.position + new Vector3(-2.1f, 0, -.95f));
            yield return WalkPath(room.Exit.position, true, 5f);
            Check(game.State == SessionState.Transitioning && game.CompletedLevel == 5 && game.LoadingLevel == 6,
                "Clearing the Quiet Room starts the sixth chapter transition");
            yield return WaitFor(() => game.LevelNumber == 6 && game.State == SessionState.Playing, 3f);
            Check(game.LevelNumber == 6 && game.State == SessionState.Playing,
                "The Quiet Room's live exit enters Muffled Hall");
        }

        IEnumerator TestMuffledHall()
        {
            var room = game.Campaign.Room;
            var guard = game.Creature;
            var player = game.Player;
            var noise = NoiseSystem.Instance;
            bool hasRoute = FindPath(room.Spawn, room.FinalStaging, out var approach)
                && approach.corners.Length > 2 && FindPath(room.FinalStaging, room.Exit.position, out _);
            Vector3 probe = room.Spawn + Vector3.up * 1.25f + Vector3.right * 2.8f;
            bool hitsCover = Physics.Raycast(probe, Vector3.forward, out var cover, 7f, 1, QueryTriggerInteraction.Ignore)
                && cover.collider.name == "First acoustic baffle" && cover.collider.TryGetComponent<MeshRenderer>(out var mesh)
                && mesh.enabled;
            Check(hasRoute && hitsCover && room.GetComponentsInChildren<TouchableSurface>().Length == 0,
                "Muffled Hall has a walkable route around solid echo-visible cover");
            Check(guard && guard.Role == ListenerRole.ExitGuard && !game.Campaign.SecondCreature
                && Vector3.Distance(guard.GuardPosition, room.Exit.position) < 3.5f
                && game.Campaign.HintHeading == "MUFFLED HALL",
                "Muffled Hall starts with a close-tap hint and one guard at the far exit");
            int beforeTap = noise.EmittedCount;
            player.TapCane();
            Check(noise.EmittedCount == beforeTap + 1 && noise.ActivePulseCount > 0,
                "A nearby cane tap still creates a ripple in Muffled Hall");

            fixtures.Add("Staged behind Muffled Hall's last baffle. The player throws a real tin can and walks through the final exit while the guard inspects it, with capture active.");
            player.EnterLevel(room.FinalStaging);
            yield return null;
            var can = NearestProp(room, null);
            if (!Check(can && can.DisplayName == "Tin can" && ThrowToward(can, room.PrimaryLure),
                "A reachable tin can can be thrown from the final baffle")) yield break;
            yield return WaitFor(() => ImpactFrom(can).EventId > 0 && guard.IsLingeringAtDistraction, 5f);
            int impactId = ImpactFrom(can).EventId;
            if (!Check(impactId > 0 && guard.IsLingeringAtDistraction && guard.ClaimedNoiseEventId == impactId,
                "The guard hears and inspects the real tin-can impact in the muffled hall")) yield break;
            yield return WalkPath(room.Exit.position, false, 4f);
            Check(game.LevelNumber == 6 && game.State == SessionState.Escaped,
                "Walking through the live sixth-chapter exit completes the campaign");
        }

        static bool HiddenSurface(TouchableSurface surface)
        {
            return !surface.IsRevealed && Array.TrueForAll(surface.GetComponentsInChildren<Renderer>(), renderer => !renderer.enabled);
        }

        bool ThrowToward(ThrowableObject prop, Vector3 landing)
        {
            var player = game.Player;
            player.PickUp(prop);
            if (player.HeldObject != prop) return false;
            var camera = player.ViewCamera.transform;
            Vector3 direction = landing - camera.position;
            direction.y = 0f;
            float floorHeight = camera.position.y - landing.y - prop.HoldRadius * .5f;
            float travelTime = Mathf.Sqrt(Mathf.Max(.1f, 2f * floorHeight / -Physics.gravity.y));
            float speed = Mathf.Clamp((direction.magnitude - .7f) / travelTime, 7.2f, 15f);
            Vector3 aim = camera.position + (direction.normalized + Vector3.down * .14f) * 8f;
            player.GuideLookAt(aim, 1f);
            player.ThrowHeld((camera.forward + Vector3.up * .14f).normalized * speed);
            return player.HeldObject != prop;
        }

        ThrowableObject NearestProp(HaunterLevelWorld room, ThrowableObject omit)
        {
            ThrowableObject best = null;
            float distance = game.Player.PickupReach;
            foreach (var item in room.GetComponentsInChildren<ThrowableObject>())
            {
                if (item == omit) continue;
                float candidate = Vector3.Distance(game.Player.ViewCamera.transform.position, item.transform.position);
                if (candidate >= distance) continue;
                best = item;
                distance = candidate;
            }
            return best;
        }

        NoiseEvent ImpactFrom(ThrowableObject item) => impacts.Find(noise => noise.Source == item.gameObject);

        static void LogLure(string side, NoiseEvent noise, ListenerCreature guard, ListenerCreature roamer)
        {
            Debug.Log($"HAUNTER_EXPANSION_LURE {side} event={noise.EventId} at={noise.Position} loudness={noise.Loudness:F2} "
                + $"guard={guard.transform.position}/{guard.ClaimedNoiseEventId} roamer={roamer.transform.position}/{roamer.ClaimedNoiseEventId}");
        }

        IEnumerator WalkPath(Vector3 destination, bool crouch, float seconds)
        {
            var player = game.Player;
            if (!FindPath(player.transform.position, destination, out var path)) yield break;
            int level = game.LevelNumber;
            float until = Time.time + seconds;
            foreach (Vector3 corner in path.corners)
            {
                while (game.State == SessionState.Playing && game.LevelNumber == level && Time.time < until)
                {
                    Vector3 delta = corner - player.transform.position;
                    delta.y = 0f;
                    if (delta.sqrMagnitude <= .13f * .13f) break;
                    Vector3 direction = player.transform.InverseTransformDirection(delta.normalized);
                    player.ApplyMovement(new Vector2(direction.x, direction.z), crouch, false);
                    yield return null;
                }
            }
            yield return null;
        }

        static bool FindPath(Vector3 from, Vector3 to, out NavMeshPath path)
        {
            path = new NavMeshPath();
            return NavMesh.SamplePosition(from, out var start, 1.2f, NavMesh.AllAreas)
                && NavMesh.SamplePosition(to, out var end, 1.2f, NavMesh.AllAreas)
                && NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path)
                && path.status == NavMeshPathStatus.PathComplete;
        }

        static bool SamePath(NavMeshPath a, NavMeshPath b)
        {
            Vector3[] first = a.corners, second = b.corners;
            if (first.Length != second.Length) return false;
            for (int i = 0; i < first.Length; ++i)
                if (Vector3.Distance(first[i], second[i]) > .001f) return false;
            return true;
        }

        static bool NearPatrol(ListenerCreature listener, Vector3[] route)
        {
            foreach (var point in route) if (Vector3.Distance(listener.transform.position, point) < 1.4f) return true;
            return false;
        }

        static IEnumerator WaitFor(Func<bool> condition, float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds * 2f;
            while (!condition() && Time.realtimeSinceStartup < until) yield return null;
        }

        bool Check(bool condition, string name)
        {
            (condition ? passed : failed).Add(name);
            Debug.Log((condition ? "HAUNTER_EXPANSION_PASS " : "HAUNTER_EXPANSION_FAIL ") + name);
            return condition;
        }

        void Finish()
        {
            if (finished) return;
            finished = true;
            string report = JsonUtility.ToJson(new Report
            {
                passed = passed.ToArray(), failed = failed.ToArray(), errors = errors.ToArray(), fixtures = fixtures.ToArray()
            }, true);
#if UNITY_WEBGL && !UNITY_EDITOR
            BrowserBridge.RecordSmokeReport(report);
#else
            string folder = Path.Combine(Path.GetDirectoryName(Application.dataPath), "ExpansionEvidence");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "expansion-report.json"), report);
#endif
            Debug.Log("HAUNTER_EXPANSION_FINISHED passed=" + passed.Count + " failed=" + failed.Count + " errors=" + errors.Count);
#if !UNITY_WEBGL || UNITY_EDITOR
            Application.Quit(failed.Count == 0 && errors.Count == 0 ? 0 : 1);
#endif
        }

        void OnDestroy()
        {
            Application.logMessageReceived -= Log;
            NoiseSystem.Emitted -= OnEmission;
            NoiseSystem.Heard -= OnHearing;
        }
    }
}
