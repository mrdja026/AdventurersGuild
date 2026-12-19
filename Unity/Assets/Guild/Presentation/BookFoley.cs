using Guild.Simulation;
using UnityEngine;

public sealed partial class GuildBoard
{
    // The book is heard from the reader's seat, regardless of the courtyard
    // camera, simulation speed or whether a preview miniature is moving.
    enum Sound { Turn1, Turn2, Turn3, Open, Close, Quill1, Quill2, Quill3, Strike, Stamp1, Stamp2, Die1, Die2, Tap }
    readonly AudioClip[] bookClips = new AudioClip[(int)Sound.Tap+1];
    AudioSource paperVoice, penVoice, pressVoice, tapVoice;
    int heardPage, paperTake, penTake, stampTake;
    float lastTap = -1;
    bool recordingBook;
    Battle heardBattle;
    int heardTurn=-1;
    int AudiblePage => MenuVisible ? 100+(int)leaf : InCourtyard || WatchingBattle ? NoSpread : ChapterNumber;
    float BookLevel => (100-currentOptions.bookAttenuation)*.01f;

    void InitBookFoley()
    {
        heardPage = AudiblePage;
        for (int i=0;i<bookClips.Length;i++)
        {
            bookClips[i]=Resources.Load<AudioClip>("BookSounds/"+(Sound)i);
            if (!bookClips[i]) Debug.LogWarning("Missing book sound "+(Sound)i);
        }
        AudioSource Voice()
        {
            var voice=gameObject.AddComponent<AudioSource>();
            voice.playOnAwake=false;
            voice.spatialBlend=0;
            voice.bypassReverbZones=true;
            voice.dopplerLevel=0;
            return voice;
        }
        paperVoice=Voice();
        penVoice=Voice();
        pressVoice=Voice();
        tapVoice=Voice();
    }

    void PlayBook(AudioSource voice,Sound sound,float gain,float pan=0,float delay=0,float level=-1)
    {
        if (SmokeTest && !recordingBook) return;
        if (level<0) level=BookLevel;
        if (level<=0 || !bookClips[(int)sound]) return;
        // One voice per material bounds the mix during quick edits. A new stroke
        // replaces a pending one instead of building up a queue of hand sounds.
        voice.Stop();
        voice.volume=gain*level;
        voice.panStereo=pan;
        voice.clip=bookClips[(int)sound];
        if (delay>0) voice.PlayDelayed(delay);
        else voice.Play();
    }

    void HushBook()
    {
        paperVoice.Stop();
        penVoice.Stop();
        pressVoice.Stop();
        tapVoice.Stop();
    }

    // Sample the final destination once per frame. Several navigation calls
    // can share a click, such as opening a hero directly from the courtyard.
    void SoundNavigation()
    {
        int page=AudiblePage, prior=heardPage;
        heardPage=page;
        if (prior==page) return;
        // A draft can have ink scheduled for the far side of a page turn.
        if (prior==(int)Chapter.Week*2) penVoice.Stop();
        if (currentOptions.mutePages || paperVoice.isPlaying) return;
        if (prior==NoSpread || page==NoSpread)
        {
            PlayBook(paperVoice,page==NoSpread ? Sound.Close : Sound.Open,.62f);
            return;
        }
        if ((prior>=100)!=(page>=100))
        {
            TouchBookmark();
            return;
        }
        PlayBook(paperVoice,Sound.Turn1+(paperTake++ % 3),.68f,page>prior ? .12f : -.12f);
    }

    void TouchBookmark()
    {
        if (BookTime-lastTap<.085f) return;
        lastTap=BookTime;
        PlayBook(tapVoice,Sound.Tap,.29f);
    }

    // Only the visible die makes a sound. Never queue rolls when a spectator
    // rejoins a battle, and leave fast-forward quiet.
    void SoundDice()
    {
        if (Game.Phase!=TripPhase.Fighting || Game.TurnProgress<.31f) return;
        if (heardBattle==Game.Encounter && heardTurn==Game.TurnIndex) return;
        heardBattle=Game.Encounter;
        heardTurn=Game.TurnIndex;
        if (Game.Speed==0 || Game.Speed>2 || Game.Encounter.Turns[heardTurn].Die==0 || Game.TurnProgress>.48f) return;
        PlayBook(tapVoice,heardTurn%2==0 ? Sound.Die1 : Sound.Die2,.42f);
    }

    void WriteOrder()
    {
        if (orderMark==OrderMark.Conflict) { TouchBookmark(); return; }
        if (orderMark!=OrderMark.Draft) return;
        PlayBook(penVoice,Sound.Quill1+(penTake++ % 3),.52f,-.10f,
            BookMotion ? Mathf.Max(0,markedAt-BookTime) : 0);
    }

    void StrikeOrder()
    {
        pressVoice.Stop();
        PlayBook(penVoice,Sound.Strike,.47f,-.10f);
    }

    void StampOrder()
    {
        PlayBook(pressVoice,Sound.Stamp1+(stampTake++ % 2),.8f,-.12f,
            BookMotion ? Mathf.Max(0,markedAt-BookTime)+SealContact : 0);
    }
}
