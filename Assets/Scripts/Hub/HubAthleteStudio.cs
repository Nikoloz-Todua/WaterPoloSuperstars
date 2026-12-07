using TMPro;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEngine;
using UnityEngine.UI;

namespace ToduStudios.WaterPolo.Hub
{
    public sealed partial class HubView
    {
        [SerializeField] AthleteStudioCatalog athleteStudio;
        PracticeAppearance? returnedFromPractice;
        static readonly string[] StudioColors = { "Gray", "Blue", "Red", "Green", "White", "Black" };
        static readonly Color[] StudioPalette =
        {
            new(.46f, .49f, .53f), new(.055f, .24f, .68f), new(.74f, .052f, .10f),
            new(.035f, .46f, .21f), new(.94f, .95f, .98f), new(.033f, .04f, .055f)
        };

        void ShowAthleteStudio()
        {
            if (athleteStudio == null || athleteStudio.athletes.Length == 0) return;
            var viewer = HubWidgets.Panel(content, "StudioViewport", .015f, .025f, .535f, .95f, HubWidgets.Navy);
            var image = HubWidgets.Rect(viewer, "StudioOrbitSurface", .015f, .11f, .97f, .87f);
            image.gameObject.AddComponent<RawImage>();
            var stage = image.gameObject.AddComponent<AthleteStudioStage>();
            var draft = returnedFromPractice;
            returnedFromPractice = null;
            int selected = draft.HasValue ? Mathf.Clamp(draft.Value.AthleteIndex, 0, athleteStudio.athletes.Length - 1) : 0;
            stage.Open(athleteStudio, selected);
            var athlete = HubWidgets.Text(viewer, "StudioAthlete", athleteStudio.athletes[selected].name, .045f, .905f, .66f, .06f, 24, Color.white);
            if (athleteStudio.athletes.Length > 1)
            {
                HubWidgets.Button(viewer, "NextPreparedAthlete", "NEXT", .73f, .91f, .23f, .056f, () =>
                {
                    selected = (selected + 1) % athleteStudio.athletes.Length;
                    stage.SelectAthlete(selected);
                    athlete.text = athleteStudio.athletes[selected].name;
                });
            }
            HubWidgets.Text(viewer, "OrbitHint", "Drag to orbit   ·   Wheel / pinch to zoom", .05f, .105f, .90f, .05f, 20,
                HubWidgets.Muted, TextAlignmentOptions.Center);
            string[] frames = { "Full", "Upper", "Cap", "Hands", "Suit", "Legs", "Reset" };
            float presetWidth = .95f / frames.Length;
            for (int i = 0; i < frames.Length; i++)
            {
                int preset = i;
                HubWidgets.Button(viewer, "Frame" + frames[i], frames[i], .025f + i * presetWidth, .022f, presetWidth - .008f, .069f, () =>
                {
                    if (preset == frames.Length - 1) stage.ResetCamera();
                    else stage.FrameCamera((AthleteStudioStage.Frame)preset);
                });
            }

            var panel = HubWidgets.Panel(content, "StudioControls", .565f, .025f, .42f, .95f, HubWidgets.Navy);
            HubWidgets.Text(panel, "KitHeading", "TEAM KIT", .045f, .917f, .40f, .065f, 29, HubWidgets.Cyan);
            var detail = HubWidgets.Text(panel, "StudioKitStatus", "", .43f, .919f, .53f, .06f, 20,
                HubWidgets.Muted, TextAlignmentOptions.Right);
            int[] choices = { draft?.Primary ?? 0, draft?.Accent ?? 4, draft?.Cap ?? 1 };
            bool stripe = draft?.Colors.sideStripe ?? false;
            bool capOn = draft?.CapOn ?? true;
            void UpdateKit()
            {
                var colors = AthleteKitColors.Source;
                colors.preserveSourceGarment = choices[0] == 0 && !stripe;
                colors.garment = StudioPalette[choices[0]];
                colors.garmentSecondary = StudioPalette[choices[1]];
                colors.cap = StudioPalette[choices[2]];
                colors.capSecondary = Color.Lerp(colors.cap, Color.white, .29f);
                colors.sideStripe = stripe;
                stage.Kit.Set(colors);
                stage.Equipment.WearCap(capOn);
                detail.text = $"{StudioColors[choices[0]]} suit  /  {(capOn ? StudioColors[choices[2]] + " cap" : "Cap off")}";
            }
            var labels = new[] { "Primary", "Accent", "Cap" };
            for (int row = 0; row < labels.Length; row++)
            {
                int channel = row;
                float y = .84f - row * .073f;
                HubWidgets.Text(panel, "KitChannel" + row, labels[row], .045f, y, .188f, .062f, 21, HubWidgets.Muted);
                for (int i = 0; i < StudioColors.Length; i++)
                {
                    int swatch = i;
                    var button = HubWidgets.Button(panel, labels[row] + StudioColors[i], StudioColors[i],
                        .225f + i * .124f, y, .115f, .063f, () => { choices[channel] = swatch; UpdateKit(); }, StudioPalette[i]);
                    if (i == 4 || i == 0) button.GetComponentInChildren<TMP_Text>().color = HubWidgets.Navy;
                    button.GetComponentInChildren<TMP_Text>().fontSizeMin = 15;
                }
            }
            var pattern = HubWidgets.Button(panel, "StripePattern", "SOLID", .045f, .607f, .29f, .063f, null);
            var capToggle = HubWidgets.Button(panel, "CapToggle", "CAP ON", .353f, .607f, .29f, .063f, null);
            var patternLabel = pattern.GetComponentInChildren<TMP_Text>();
            var capLabel = capToggle.GetComponentInChildren<TMP_Text>();
            void ToggleLabels() { patternLabel.text = stripe ? "SIDE STRIPE" : "SOLID"; capLabel.text = capOn ? "CAP ON" : "CAP OFF"; }
            pattern.onClick.AddListener(() => { stripe = !stripe; ToggleLabels(); UpdateKit(); });
            capToggle.onClick.AddListener(() => { capOn = !capOn; ToggleLabels(); UpdateKit(); });
            HubWidgets.Button(panel, "ResetKit", "RESET KIT", .66f, .607f, .29f, .063f, () =>
            {
                choices[0] = 0; choices[1] = 4; choices[2] = 1;
                stripe = false; capOn = true;
                ToggleLabels();
                UpdateKit();
            });
            ToggleLabels();
            UpdateKit();
            HubWidgets.Button(viewer, "OpenPracticePool", "PRACTICE POOL", .055f, .153f, .32f, .066f, () =>
                HubApplication.Instance.OpenPractice(new PracticeAppearance(athleteStudio.athletes[selected].prefab,
                    selected, stage.Kit.Colors, capOn, choices[0], choices[1], choices[2])), HubWidgets.Cyan)
                    .GetComponentInChildren<TMP_Text>().color = HubWidgets.Navy;

            HubWidgets.Text(panel, "MotionHeading", "MOVEMENT", .045f, .518f, .4f, .073f, 29, HubWidgets.Cyan);
            var motion = HubWidgets.Text(panel, "CurrentMotion", "Standing · animation", .40f, .52f, .55f, .07f, 20,
                HubWidgets.Muted, TextAlignmentOptions.Right);
            var speed = HubWidgets.Text(panel, "PreviewSpeed", "1×", .80f, .013f, .148f, .049f, 20,
                HubWidgets.Cyan, TextAlignmentOptions.Right);
            for (int i = 0; i < athleteStudio.moves.Length; i++)
            {
                int index = i;
                var move = athleteStudio.moves[index];
                HubWidgets.Button(panel, "Motion" + i, move.name, .045f + i % 4 * .23f, .439f - i / 4 * .078f,
                    .213f, .065f, () =>
                    {
                        stage.SelectMove(index);
                        string kind = move.motion switch
                        {
                            AthleteStudioCatalog.Motion.Clip => "animation",
                            AthleteStudioCatalog.Motion.Block => "left and right",
                            AthleteStudioCatalog.Motion.Keeper => "save series and outlet",
                            AthleteStudioCatalog.Motion.Steal => "left and right",
                            _ => "ball pose"
                        };
                        motion.text = $"{move.name} · {kind}";
                    }).GetComponentInChildren<TMP_Text>().fontSizeMin = 16;
            }
            string[] playback = { "Play", "Pause", "Replay", "1×", "½×", "¼×" };
            for (int i = 0; i < playback.Length; i++)
            {
                int action = i;
                HubWidgets.Button(panel, "Playback" + i, playback[i], .045f + .151f * i, .095f, .14f, .062f, () =>
                {
                    switch (action)
                    {
                        case 0: stage.Resume(); break;
                        case 1: stage.Playing = false; break;
                        case 2: stage.Replay(); break;
                        default: stage.Speed = action == 3 ? 1f : action == 4 ? .5f : .25f; speed.text = playback[action]; break;
                    }
                });
            }
            HubWidgets.Text(panel, "StudioContext", "Dry studio  ·  Local kit preview", .045f, .013f, .71f, .049f, 20, HubWidgets.Muted);
        }
    }
}
