#if UNITY_STANDALONE && !UNITY_EDITOR
using System.Collections;
using System.Linq;
using Guild.Simulation;
using UnityEngine;

public sealed partial class GuildBoard
{
    IEnumerator CheckCharacters()
    {
        var original=Game;
        bool reduce=currentOptions.reduceMotion;
        currentOptions.reduceMotion=true;
        var game=new GuildWeek(39);
        SetCampaign(game);
        ShowCourtyard(false);
        Go(Chapter.Heroes);
        PickMember(3);
        OpenLife(LifePage.Mentors);
        bool valid=PairMentor("iva") && game.Heroes[3].MentorId=="iva";
        yield return null;
        ScreenCapture.CaptureScreenshot("Mentorship.png");
        yield return null;

        // Earn the choices and relationships through actual trips.
        for (int i=0;i<10;i++)
        {
            while (game.Injured("milos")) game.Step();
            if (!game.Dispatch(game.Party.ToArray(),new Priority[4],Stance.Balanced,Retreat.LastStanding))
            {
                valid=false;
                break;
            }
            game.EndDay();
            while (game.OnQuest) game.Step();
            if (game.Heroes[3].Level>=2 && game.Heroes.Any(h=>h.FriendId!="")) break;
        }
        var friend=game.Heroes.FirstOrDefault(h=>h.FriendId!="");
        if (friend==null || game.PerkOffers("mira").Count!=3)
        {
            Debug.LogError("FAIL heroes did not earn a friendship and choice");
            Application.Quit(1);
            yield break;
        }
        Go(Chapter.Quests);
        yield return null;
        ScreenCapture.CaptureScreenshot("ReturnPerks.png");
        yield return null;
        valid &= FollowLifeLink(friend.Id) && selected==game.Heroes.ToList().IndexOf(friend);
        yield return null;
        ScreenCapture.CaptureScreenshot("Chronicle.png");
        yield return null;
        valid &= FollowLifeLink(friend.FriendId) && game.Heroes[selected].FriendId==friend.Id;
        yield return null;
        ScreenCapture.CaptureScreenshot("Friend.png");
        yield return null;
        PickMember(3);
        OpenLife(LifePage.Perks);
        var perk=game.PerkOffers("mira")[0];
        proposedPerk=perk;
        yield return null;
        ScreenCapture.CaptureScreenshot("Perks.png");
        yield return null;
        valid &= SealPerk(perk) && !SealPerk(perk);
        var restored=GuildWeek.Load(game.Save());
        valid &= restored.Heroes[3].Perks.SingleOrDefault()==perk && restored.Heroes[3].MentorId=="iva";
        yield return null;
        ScreenCapture.CaptureScreenshot("Specialty.png");
        yield return null;
        OpenLife(LifePage.Levels);
        SelectJourneyLevel(2);
        valid &= restored.Heroes[3].LevelEntry(2)?.Detail.Contains("Expedition")==true &&
            restored.Heroes[3].FeatEntry(2)?.Title==Perks.Name(perk);
        yield return null;
        ScreenCapture.CaptureScreenshot("EarnedLevel.png");
        yield return null;
        OpenLife(LifePage.Scores);
        Go(Chapter.Roster);
        SetCampaign(original);
        currentOptions.reduceMotion=reduce;
        if (!valid) { Debug.LogError("FAIL character folio"); Application.Quit(1); yield break; }
        Debug.Log("PASS mentor, linked chronicles, perk choice and persistence");
        yield return null;
    }
}
#endif
