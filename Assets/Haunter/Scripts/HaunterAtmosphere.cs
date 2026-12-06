using UnityEngine;

namespace Haunter
{
    /// <summary>Plays non-spatial score independently of the gameplay echoes.</summary>
    public sealed class HaunterAtmosphere : MonoBehaviour
    {
        public enum Cue { None, Return, Diversion, PlayerAlert, Door, Escape }

        static readonly string[] RoomLoops = { "Archive", "Courtyard", "Ballroom", "Maze", "Stillroom", "Stillroom" };
        static readonly string[] CueFiles = { "", "ScoreReturn", "ScoreRelief", "ScoreFear", "ScoreDoor", "ScoreEscape" };
        static readonly float[] CueGains = { 0f, .21f, .26f, .28f, .23f, .25f };
        readonly AudioClip[] cues = new AudioClip[CueFiles.Length];
        readonly AudioClip[] ambiences = new AudioClip[RoomLoops.Length];
        GameSession session;
        HaunterCampaign campaign;
        AudioSource room, score, tail;
        ListenerCreature primaryGuard, secondaryGuard;
        bool primaryReturning, secondaryReturning;
        Cue previousSituation;
        float cueStartedAt;
        float pausedAt;
        bool voicesPaused;

        public Cue CurrentCue { get; private set; }
        public int CueSerial { get; private set; }
        public bool AmbiencePlaying => room && room.isPlaying && room.volume > .01f;

        public void Initialize(GameSession game, HaunterCampaign levels)
        {
            session = game;
            campaign = levels;
        }

        void Start()
        {
            if (!NoiseSystem.Instance || !NoiseSystem.Instance.PlaybackAvailable) return;
            room = AddVoice(160);
            room.loop = true;
            score = AddVoice(138);
            tail = AddVoice(138);
            for (int i = 0; i < RoomLoops.Length; i++)
                ambiences[i] = Resources.Load<AudioClip>("HaunterSounds/" + RoomLoops[i]);
            for (int i = 1; i < CueFiles.Length; i++)
                cues[i] = Resources.Load<AudioClip>("HaunterSounds/" + CueFiles[i]);
            SetLevel(campaign.Level);
        }

        AudioSource AddVoice(int priority)
        {
            var voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 0f;
            // Give spatial steps, throws and taps priority over the music.
            voice.priority = priority;
            voice.volume = 0f;
            return voice;
        }

        public void SetLevel(int number)
        {
            CurrentCue = previousSituation = Cue.None;
            primaryGuard = secondaryGuard = null;
            primaryReturning = secondaryReturning = false;
            voicesPaused = false;
            if (!room) return;
            score.Stop();
            tail.Stop();
            room.Stop();
            room.volume = 0f;
            room.clip = ambiences[Mathf.Clamp(number - 1, 0, ambiences.Length - 1)];
            if (room.clip) room.Play();
        }

        void LateUpdate()
        {
            if (!session) return;
            if (session.State == SessionState.Paused)
            {
                if (room && !voicesPaused)
                {
                    voicesPaused = true;
                    pausedAt = Time.unscaledTime;
                    room.Pause();
                    score.Pause();
                    tail.Pause();
                }
                return;
            }

            if (voicesPaused)
            {
                voicesPaused = false;
                cueStartedAt += Time.unscaledTime - pausedAt;
                room.UnPause();
                score.UnPause();
                tail.UnPause();
            }

            bool playing = session.State == SessionState.Playing;
            bool escaped = session.State == SessionState.Escaped;
            if (playing || escaped)
            {
                bool arrived = GuardArrived(session.Creature, ref primaryGuard, ref primaryReturning);
                bool secondArrived = GuardArrived(campaign.SecondCreature, ref secondaryGuard, ref secondaryReturning);
                Cue situation = escaped ? Cue.Escape : (Cue)Mathf.Max(
                    (int)Situation(session.Creature), (int)Situation(campaign.SecondCreature));

                if (situation != previousSituation)
                {
                    previousSituation = situation;
                    if (situation != Cue.None || CurrentCue == Cue.PlayerAlert)
                        ChangeCue(situation);
                }
                if (situation == Cue.None && (arrived || secondArrived))
                    ChangeCue(Cue.Door);
            }

            if (!room) return;
            if (CurrentCue != Cue.None && score.clip && !score.loop && !score.isPlaying
                && Time.unscaledTime - cueStartedAt >= score.clip.length)
                CurrentCue = Cue.None;
            float delta = Time.unscaledDeltaTime;
            float roomGain = campaign.Level == 6 ? .45f : 1f;
            float ambienceGain = (campaign.Quiet ? .095f : .145f) * roomGain;
            room.volume = Mathf.MoveTowards(room.volume, playing || escaped ? ambienceGain : 0f, delta * .38f);
            float threatGain = session.Mode == HaunterMode.UltraHard && CurrentCue != Cue.Escape ? .50f : 1f;
            float scoreGain = playing || escaped ? CueGains[(int)CurrentCue] * roomGain * threatGain : 0f;
            score.volume = Mathf.MoveTowards(score.volume, scoreGain, delta * .58f);
            tail.volume = Mathf.MoveTowards(tail.volume, 0f, delta * .76f);
            if (tail.isPlaying && tail.volume <= 0f) tail.Stop();
        }

        void ChangeCue(Cue cue)
        {
            CurrentCue = cue;
            cueStartedAt = Time.unscaledTime;
            if (cue != Cue.None) CueSerial++;
            if (!score) return;
            // Allow the previous cue a short tail instead of cutting off a ringing note.
            tail.Stop();
            (score, tail) = (tail, score);
            score.volume = 0f;
            score.loop = cue == Cue.PlayerAlert;
            score.clip = cues[(int)cue];
            if (score.clip) score.Play();
        }

        static Cue Situation(ListenerCreature creature)
        {
            if (!creature) return Cue.None;
            if (creature.IsInvestigatingPlayer || creature.IsPursuingBySight || creature.IsSearchingBySight)
                return Cue.PlayerAlert;
            if (creature.IsInvestigating) return Cue.Diversion;
            if (creature.IsReturningToRole && creature.TravelRemaining > .55f) return Cue.Return;
            return Cue.None;
        }

        static bool GuardArrived(ListenerCreature guard, ref ListenerCreature previous, ref bool wasReturning)
        {
            bool sameGuard = guard && previous == guard;
            bool arrived = sameGuard && wasReturning && guard.IsGuardingExit;
            wasReturning = guard && guard.IsReturningToExit && ((sameGuard && wasReturning) || guard.TravelRemaining > .55f);
            previous = guard;
            return arrived;
        }
    }
}
