using System;
using UnityEngine;

namespace ToduStudios.WaterPolo.WaterVisuals
{
    [Serializable]
    public struct AthleteKitColors
    {
        public bool preserveSourceGarment;
        public Color garment, garmentSecondary, cap, capSecondary;
        public bool sideStripe;
        public Texture2D teamLogo;

        public static AthleteKitColors Source => new()
        {
            preserveSourceGarment = true, garment = new Color(.46f, .49f, .53f),
            garmentSecondary = Color.white, cap = new Color(.045f, .21f, .68f),
            capSecondary = new Color(.13f, .34f, .75f)
        };
    }

    /// <summary>One scope-local team draft can drive all compatible equipment bindings.</summary>
    public sealed class AthleteTeamKit
    {
        public AthleteKitColors Colors { get; private set; }
        public event Action Changed;

        public AthleteTeamKit(AthleteKitColors colors) => Colors = colors;

        public void Set(AthleteKitColors colors)
        {
            Colors = colors;
            Changed?.Invoke();
        }
    }

    [DisallowMultipleComponent]
    public sealed class AthleteStudioKit : MonoBehaviour
    {
        static readonly int Garment = Shader.PropertyToID("_GarmentColor");
        static readonly int Secondary = Shader.PropertyToID("_GarmentSecondary");
        static readonly int GarmentOptions = Shader.PropertyToID("_GarmentOptions");
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        [SerializeField] SkinnedMeshRenderer body, cap, number;
        AthleteTeamKit team;
        MaterialPropertyBlock properties;
        Color? competitionCap;
        bool goalkeeper;
        bool capWorn = true;
        int capNumber = 7;
        int cappedHair = -1;

        public bool CapWorn => capWorn;

        public void Configure(SkinnedMeshRenderer skin, SkinnedMeshRenderer fittedCap, SkinnedMeshRenderer printing)
        {
            body = skin;
            cap = fittedCap;
            number = printing;
        }

        public void Bind(AthleteTeamKit draft, bool keeper = false, int numberValue = 7, Color? capOverride = null)
        {
            if (team != null) team.Changed -= Apply;
            team = draft;
            goalkeeper = keeper;
            competitionCap = capOverride;
            capNumber = numberValue;
            if (isActiveAndEnabled && team != null) team.Changed += Apply;
            Apply();
        }

        public void WearCap(bool worn)
        {
            capWorn = worn;
            cap.enabled = worn;
            number.enabled = worn;
            if (cappedHair >= 0) body.SetBlendShapeWeight(cappedHair, worn ? 100f : 0f);
        }

        void OnEnable()
        {
            if (team != null) team.Changed += Apply;
            if (body != null)
                for (int i = 0; i < body.sharedMesh.blendShapeCount; i++)
                    if (body.sharedMesh.GetBlendShapeName(i).EndsWith("CappedHair", StringComparison.Ordinal))
                        cappedHair = i;
            Apply();
        }

        void OnDisable()
        {
            if (team != null) team.Changed -= Apply;
        }

        void Apply()
        {
            if (body == null || cap == null || number == null) return;
            var colors = team?.Colors ?? AthleteKitColors.Source;
            properties ??= new MaterialPropertyBlock();
            properties.Clear();
            properties.SetColor(Garment, colors.garment);
            properties.SetColor(Secondary, colors.garmentSecondary);
            properties.SetVector(GarmentOptions, new Vector4(colors.preserveSourceGarment ? 0 : 1, colors.sideStripe ? 1 : 0, 0, 0));
            body.SetPropertyBlock(properties);
            var shell = competitionCap ?? (goalkeeper ? new Color(.72f, .046f, .075f) : colors.cap);
            properties.Clear();
            properties.SetColor(BaseColor, shell);
            cap.SetPropertyBlock(properties, 0);
            properties.SetColor(BaseColor, goalkeeper ? Color.Lerp(shell, Color.white, .30f) : colors.capSecondary);
            cap.SetPropertyBlock(properties, 1);
            properties.Clear();
            AthleteEquipment.SetNumber(number, capNumber, properties);
            WearCap(capWorn);
        }
    }
}
