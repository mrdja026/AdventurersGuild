#if UNITY_STANDALONE && !UNITY_EDITOR
using Guild.Simulation;
using System.Collections;
using System.IO;
using UnityEngine;

public sealed partial class GuildBoard
{
    // -guildSmoke -guildMusic captures the player mix, isolated from the
    // book-only silence and event-count assertions in PlayerCheck.
    IEnumerator CheckMusic()
    {
        while (!UnityEngine.Rendering.SplashScreen.isFinished) yield return null;
        SetCampaign(new GuildWeek(39));
        Time.captureFramerate = 24;
        var end = new WaitForEndOfFrame();
        recordingBook = AudioRenderer.Start();
        bool valid = recordingBook;
        StartCoroutine(PlayScore());
        Debug.Log($"Music capture {AudioSettings.outputSampleRate} Hz {AudioSettings.speakerMode}");
        void Check(Arrangement expected)
        {
            float gain = score[(int)expected].volume;
            Debug.Log($"Music {expected} gain {gain} sample {score[0].timeSamples}");
            valid &= CurrentMusic == expected && gain > .35f;
            foreach (var source in score)
            {
                valid &= source.loop && source.pitch == 1 && (source == score[(int)expected] || source.volume == 0);
                if (source == score[(int)Arrangement.Pause])
                    valid &= source.isPlaying == (expected == Arrangement.Pause);
                else valid &= source.isPlaying && Mathf.Abs(source.timeSamples-score[0].timeSamples) < 1024;
            }
        }
        using (var output = new BinaryWriter(File.Create(Path.Combine(Application.dataPath,"Music.f32"))))
        {
            int heldBlock = 0, heldMs = 0;
            bool fullAnthem = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-guildAnthem") >= 0;
            for (int f=0; f<1200; f++)
            {
                switch (f)
                {
                    case 60: Check(Arrangement.Training); ShowCourtyard(false); break;
                    case 120: Check(Arrangement.Journal); Go(Chapter.Training); break;
                    case 180: Check(Arrangement.Training); OpenQuests(); break;
                    case 202: valid &= SealQuest(); break;
                    case 228:
                        AdvanceToDeparture();
                        WatchBattle();
                        if (Game.Phase == TripPhase.Outbound) NextBlock();
                        valid &= Game.Phase == TripPhase.Fighting;
                        ChangeSpeed(1);
                        break;
                    case 276: Check(Arrangement.Combat); ChooseSpeed(0); break;
                    case 327: Check(Arrangement.Pause); ChooseSpeed(1); break;
                    case 335: ExitBattle(); break;
                    case 396: Check(Arrangement.Journal); WatchBattle(); break;
                    case 405: ExitBattle(); break;
                    case 411: ShowCourtyard(true); break;
                    case 462: Check(Arrangement.Training); OpenPause(); break;
                    case 476: OpenSettings(); break;
                    case 483: ScreenCapture.CaptureScreenshot("MusicSettings.png"); break;
                    case 510: Check(Arrangement.Pause); draft.musicAttenuation=100; break;
                    case 535:
                        valid &= BookLevel==1;
                        draft.mutePages=true;
                        KeepSettings();
                        ResumeGame();
                        break;
                    case 548: ShowCourtyard(false); break;
                    case 565:
                        valid &= !paperVoice.isPlaying;
                        OpenSettings();
                        draft.musicAttenuation=0;
                        KeepSettings();
                        break;
                    case 615: Check(Arrangement.Pause); ResumeGame(); break;
                    case 666: Check(Arrangement.Journal); ShowCourtyard(true); ChooseSpeed(1); break;
                    case 720:
                        ChooseSpeed(0);
                        heldBlock=Game.Block;
                        heldMs=Game.ElapsedMs;
                        break;
                    case 1000:
                        Check(Arrangement.Pause);
                        if (fullAnthem)
                        {
                            var anthem = score[(int)Arrangement.Pause];
                            int before = anthem.timeSamples;
                            for (int frame=0; frame<Mathf.CeilToInt(anthem.clip.length*24); frame++)
                            {
                                yield return end;
                                float level = CaptureStereo(output);
                                valid &= level>=0 && level<1;
                            }
                            Debug.Log($"Anthem {anthem.clip.length:F2}s, loop samples {before} to {anthem.timeSamples}");
                            valid &= Mathf.Abs(anthem.timeSamples-before)<anthem.clip.frequency/10;
                            Check(Arrangement.Pause);
                        }
                        valid &= Game.Block==heldBlock && Game.ElapsedMs==heldMs;
                        ShowCourtyard(false);
                        break;
                    case 1050: Check(Arrangement.Journal); ShowCourtyard(true); break;
                    case 1100: Check(Arrangement.Pause); ChooseSpeed(1); break;
                    case 1150: Check(Arrangement.Training); NextBlock(); break;
                    case 1197: Check(Arrangement.Training); break;
                }
                yield return end;
                float peak = CaptureStereo(output);
                valid &= peak>=0 && peak<1;
                if (f==530 || f==559) valid &= peak<.0001f;
                if (f==54 || f==113 || f==319 || f==800 || f==921) valid &= peak>.001f;
            }
        }
        recordingBook=false;
        AudioRenderer.Stop();
        Time.captureFramerate=0;
        if (valid) Debug.Log("PASS score playback, pause menu, clock pause, journal, resume, muted music and page settings");
        else Debug.LogError("FAIL guild music capture");
        Application.Quit(valid ? 0 : 1);
    }
}
#endif
