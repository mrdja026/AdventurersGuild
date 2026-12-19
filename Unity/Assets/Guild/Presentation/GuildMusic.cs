using System.Collections;
using Guild.Simulation;
using UnityEngine;

public sealed partial class GuildBoard
{
    enum Arrangement { Journal, Training, Combat, Pause }
    readonly AudioSource[] score = new AudioSource[(int)Arrangement.Pause + 1];

    Arrangement CurrentMusic
    {
        get
        {
            if (MenuVisible)
                return inCampaign && (leaf == Leaf.Pause || leaf == Leaf.Settings || leaf == Leaf.DisplayCheck)
                    ? Arrangement.Pause : Arrangement.Journal;
            if (playerPaused && (WatchingBattle || InCourtyard || chapter == Chapter.Training))
                return Arrangement.Pause;
            if (WatchingBattle)
                return Game.Phase == TripPhase.Fighting ? Arrangement.Combat : Arrangement.Journal;
            return InCourtyard || chapter == Chapter.Training ? Arrangement.Training : Arrangement.Journal;
        }
    }

    IEnumerator PlayScore()
    {
        // All three gameplay arrangements share a downbeat. The pause anthem
        // starts at the river swell so the first sung line always follows it.
        const int anthem = (int)Arrangement.Pause;
        for (int i = 0; i < score.Length; i++)
        {
            var clip = Resources.Load<AudioClip>("Music/" + (Arrangement)i);
            bool requested = clip && clip.LoadAudioData();
#if UNITY_WEBGL && !UNITY_EDITOR
            // Web Audio decodes asynchronously. Wait before reading sample counts.
            while (requested && clip.loadState==AudioDataLoadState.Loading) yield return null;
#endif
            if (!requested || (i > 0 && i < anthem &&
                (clip.samples != score[0].clip.samples || clip.frequency != score[0].clip.frequency)))
            {
                Debug.LogWarning("Missing or mismatched guild music " + (Arrangement)i);
                yield break;
            }
            var source = score[i] = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            source.bypassReverbZones = true;
            source.priority = 32;
            source.clip = clip;
            source.loop = true;
            source.volume = 0;
        }
        double start = AudioSettings.dspTime + .15;
        for (int i = 0; i < anthem; i++) score[i].PlayScheduled(start);

        var weights = new float[score.Length];
        var from = new float[score.Length];
        int previous = -1;
        float progress = 0;
        float volume = 0;
        while (true)
        {
            float dt = Mathf.Min(.1f, FrameSeconds);
            int active = (int)CurrentMusic;
            int attenuation = leaf == Leaf.Settings || leaf == Leaf.DisplayCheck
                ? draft.musicAttenuation : currentOptions.musicAttenuation;
            volume = Mathf.MoveTowards(volume, (100-attenuation)*.0036f, dt*2);
            // Interpolate power so a quick reversal continues from the audible blend.
            if (active != previous)
            {
                if (active == anthem && !score[anthem].isPlaying) score[anthem].Play();
                weights.CopyTo(from, 0);
                previous = active;
                progress = 0;
            }
            progress = Mathf.Min(1, progress + dt / 1.65f);
            for (int i = 0; i < score.Length; i++)
            {
                weights[i] = Mathf.SmoothStep(from[i], i == active ? 1 : 0, progress);
                score[i].volume = volume * Mathf.Sqrt(weights[i]);
            }
            if (active != anthem && weights[anthem] == 0 && score[anthem].isPlaying)
                score[anthem].Stop();
            yield return null;
        }
    }
}
