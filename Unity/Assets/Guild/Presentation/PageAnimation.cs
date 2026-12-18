using System.Collections;
using UnityEngine;

public sealed partial class GuildBoard
{
    const float TurnDuration = .54f;
    const int NoSpread = -1;
    // Match the player's presentation clock during both gameplay and fixed-rate recording.
    float BookTime => Time.captureFramerate > 0 ? Time.time : Time.unscaledTime;
    bool BookMotion => !currentOptions.reduceMotion;
    int spread = NoSpread, paintedSpread = NoSpread;
    Rect sheetBounds, paintedBounds;
    bool turning, forward;
    float turnStarted, lastSample;
    bool refreshPaper;
    int ChapterNumber => (int)chapter * 2 + (chapter==Chapter.Ledger && journal ||
        chapter==Chapter.Heroes && lifePage!=LifePage.Scores ? 1 : 0);

    // Let the ink arrive just behind the leading edge of a new page.
    float InkStart => BookTime + (BookMotion && spread!=NoSpread && spread!=ChapterNumber
        ? TurnDuration * .74f : 0);
    Mesh leafMesh;
    Material leafInk;
    RenderTexture outgoing, incoming;

    void ResetTurn()
    {
        turning = false;
        spread = paintedSpread = NoSpread;
    }

    // The bookmarks have already handled input. A click on moving paper
    // flattens it without activating a control hidden under the curl.
    void PresentSpread(Rect paper, int number)
    {
        var e = Event.current;
        if (e.rawType == EventType.MouseDown || e.rawType == EventType.MouseUp ||
            e.rawType == EventType.KeyDown || e.rawType == EventType.ScrollWheel) refreshPaper = true;
        if (e.type == EventType.Repaint)
        {
            paintedSpread = number;
            var m = GUI.matrix;
            paintedBounds = new Rect(m.MultiplyPoint3x4(paper.position), paper.size*m.m00);
        }
        else if (CatchTurningPage(paper,e)) e.Use();
    }

    bool CatchTurningPage(Rect paper, Event e)
    {
        if (!turning || !(e.isMouse || e.type==EventType.ScrollWheel) || !paper.Contains(e.mousePosition))
            return false;
        if (e.type==EventType.MouseDown) turning = false;
        return true;
    }

    static RenderTexture PageSurface(string label)
    {
        var rt = new RenderTexture(Screen.width,Screen.height,0,RenderTextureFormat.ARGB32)
        {
            name = label,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        rt.Create();
        return rt;
    }

    void ReleasePages()
    {
        ResetTurn();
        if (outgoing) { outgoing.Release(); Destroy(outgoing); }
        if (incoming) { incoming.Release(); Destroy(incoming); }
        if (leafMesh) Destroy(leafMesh);
        if (leafInk) Destroy(leafInk);
        outgoing = incoming = null;
        leafMesh = null;
        leafInk = null;
    }

    // IMGUI is composited after the cameras. Sample the completed spread on
    // the GPU, so both sides of the sheet carry the actual writing and poses.
    IEnumerator AnimatePages()
    {
        var end = new WaitForEndOfFrame();
        while (true)
        {
            yield return end;
            SoundNavigation();
            int next = paintedSpread;
            paintedSpread = NoSpread;
            if (next == NoSpread || !BookMotion || Screen.width<=0 || Screen.height<=0)
            {
                if (incoming) ReleasePages();
                continue;
            }
            if (incoming && (!incoming.IsCreated() || incoming.width!=Screen.width ||
                incoming.height!=Screen.height || paintedBounds!=sheetBounds)) ReleasePages();
            if (!incoming)
            {
                incoming = PageSurface("Live spread");
                sheetBounds = paintedBounds;
            }
            // A static book needs a fresh snapshot on input, not a full-screen copy
            // at monitor refresh rate. Pose playback and mid-turn pages stay live.
            bool live = !MenuVisible && (chapter==Chapter.Heroes || chapter==Chapter.Training ||
                Game.Speed>0 && !Editing || BookTime-markedAt < 1);
            if (spread==next && !turning && !refreshPaper && !live && BookTime-lastSample<.25f) continue;
            lastSample = BookTime;
            refreshPaper = false;
            if (next!=spread)
            {
                turning = spread!=NoSpread;
                if (turning)
                {
                    forward = next>spread;
                    turnStarted = BookTime;
                    if (!outgoing) outgoing = PageSurface("Previous spread");
                    (outgoing,incoming) = (incoming,outgoing);
                }
                spread = next;
            }
            ScreenCapture.CaptureScreenshotIntoRenderTexture(incoming);
            if (!turning) continue;
            float progress = (BookTime-turnStarted)/TurnDuration;
            if (progress>=1) { turning=false; continue; }
            if (!leafInk)
            {
                var shader = Resources.Load<Shader>("Folio/Turn");
                if (!shader || !shader.isSupported)
                {
                    Debug.LogWarning("Page rendering unavailable. Using instant navigation.");
                    ReleasePages();
                    yield break;
                }
                leafInk = new Material(shader);
                leafMesh = new Mesh { name="Bound page" };
                leafMesh.MarkDynamic();
            }
            BuildLeaf(leafMesh,sheetBounds,progress,forward);
            leafInk.SetTexture("_Outgoing",outgoing);
            leafInk.SetTexture("_Incoming",incoming);
            GL.PushMatrix();
            GL.LoadPixelMatrix(0,Screen.width,Screen.height,0);
            if (leafInk.SetPass(0)) Graphics.DrawMeshNow(leafMesh,Matrix4x4.identity);
            GL.PopMatrix();
        }
    }
}
