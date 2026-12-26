using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Nodes;

namespace STS2Mobile.GameHost;

/// <summary>
/// <c>corner-taps-landscape</c>: the Back button and the confirm checkmark answer a touch with the touch areas of every iPhone
/// size, whichever simulator it runs on. Character select's checkmark is tapped without embarking; a draw pile grid's takes a
/// quick tap and a held one. It starts a run, so it is for the simulator only.
/// </summary>
internal static partial class PortraitProof
{
    private static readonly float[] PhoneShortEdges = [320f, 375f, 390f, 393f, 402f, 414f, 420f, 428f, 430f, 440f];

    private static async Task RunCornerTapsAsync(SceneTree tree, NGame game)
    {
        ClearNextStepFile();
        await EnsureLandscapeAsync(tree, game);
        var failures = new List<string>();
        void Record(float points, string control, bool passed, string rect)
        {
            GD.Print($"Corner taps: {points}pt {control} pass={passed} rect={rect} target={LandscapeSafeArea.Measure(tree.Root).TouchTarget}");
            if (!passed) failures.Add($"{points}pt {control}");
        }
        try
        {
            object stack = Prop(game.MainMenu!, "SubmenuStack")!;
            foreach (float points in PhoneShortEdges)
            {
                LandscapeSafeArea.ProofShortEdgePoints = points;
                object select = Call(stack, "GetSubmenuType", GameType(ScreensNs + "CharacterSelect.NCharacterSelectScreen"))!;
                Call(select, "InitializeSingleplayer");
                Call(stack, "Push", select);
                await WaitFramesAsync(tree, 40);
                var screen = (Control)select;
                var confirm = screen.GetNode<Control>("ConfirmButton");
                if (Prop(confirm, "IsEnabled") is not true)
                {
                    await TapAsync(tree, CentreOf(Descendants(screen).OfType<Control>().First(c => c.GetType().Name == "NCharacterSelectButton" && c.IsVisibleInTree())));
                    await WaitFramesAsync(tree, 30);
                }
                string rect = CanvasRect(confirm);
                Record(points, "character-confirm", await AnswersTapAsync(tree, confirm), rect);
                var back = screen.GetNode<Control>("BackButton");
                rect = CanvasRect(back);
                await TapAsync(tree, CentreOf(back));
                await WaitFramesAsync(tree, 25);
                Record(points, "back", FindScreen(tree, "NCharacterSelectScreen") == null, rect);
                PopAll(stack);
                await WaitFramesAsync(tree, 10);
            }

            object player = await StartProofRunAsync(tree, game, characterIndex: 0, fivePotions: false, thirtyRelics: false, pageTwo: false, closeRelicHover: true);
            await EnterEncounterAsync(Sts2, tree, player, "NIBBITS_NORMAL", 42UL);
            object overlays = StaticProp(GameType(ScreensNs + "Overlays.NOverlayStack"), "Instance")!;
            foreach (float points in PhoneShortEdges)
            {
                LandscapeSafeArea.ProofShortEdgePoints = points;
                foreach ((string kind, int holdFrames) in new[] { ("grid-quick-tap", 4), ("grid-held-tap", 20) })
                {
                    (Control grid, Task chosen) = OpenDrawPileGrid(player);
                    await WaitFramesAsync(tree, 35);
                    await TapAsync(tree, CentreOf(GridHolders(grid)[0]));
                    await WaitFramesAsync(tree, 30);
                    Control confirm = ConfirmOf(grid) ?? throw new InvalidOperationException("The grid has no confirm button.");
                    string rect = CanvasRect(confirm);
                    Vector2 at = CentreOf(confirm);
                    SendTouch(tree, at, pressed: true);
                    await WaitFramesAsync(tree, holdFrames);
                    SendTouch(tree, at, pressed: false);
                    await WaitFramesAsync(tree, 10);
                    Record(points, kind, chosen.IsCompletedSuccessfully, rect);
                    Call(overlays, "Clear");
                    await WaitFramesAsync(tree, 10);
                }
            }
        }
        finally
        {
            LandscapeSafeArea.ProofShortEdgePoints = null;
        }
        if (failures.Count > 0) throw new InvalidOperationException($"No answer to a touch: {string.Join(", ", failures)}");
    }

    /// <summary>Whether a tap reaches the button's Released signal, with the game's own handlers off it so the button does not act.</summary>
    private static async Task<bool> AnswersTapAsync(SceneTree tree, Control button)
    {
        var handlers = button.GetSignalConnectionList("Released").Select(c => c["callable"].AsCallable()).ToList();
        if (handlers.Count == 0) throw new InvalidOperationException($"{button.Name} has no Released handler.");
        foreach (Callable handler in handlers) button.Disconnect("Released", handler);
        bool released = false;
        Callable listener = Callable.From((GodotObject _) => released = true);
        button.Connect("Released", listener);
        try
        {
            await TapAsync(tree, CentreOf(button));
            await WaitFramesAsync(tree, 10);
        }
        finally
        {
            button.Disconnect("Released", listener);
            foreach (Callable handler in handlers) button.Connect("Released", handler);
        }
        return released;
    }
}
