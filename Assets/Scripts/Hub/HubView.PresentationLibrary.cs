#if UNITY_EDITOR || DEBUG
using TMPro;
using UnityEngine;
using static ToduStudios.WaterPolo.Hub.HubWidgets;

namespace ToduStudios.WaterPolo.Hub
{
    public sealed partial class HubView
    {
        void PresentationLibrary()
        {
            var app=HubApplication.Instance;
            Text(content,"StudioLabel","PRESENTATION SEED",.025f,.88f,.225f,.09f,24,Cyan);
            var input=Panel(content,"StudioSeed",.258f,.888f,.207f,.093f,Card);
            var seed=input.gameObject.AddComponent<TMP_InputField>();
            var digits=Text(input,"Seed value",app.PreviewSeed.ToString(),.06f,.04f,.88f,.92f,24);
            digits.raycastTarget=true;
            seed.textViewport=input;
            seed.textComponent=digits;
            seed.characterLimit=10;
            seed.contentType=TMP_InputField.ContentType.IntegerNumber;
            seed.text=app.PreviewSeed.ToString();
            seed.onEndEdit.AddListener(value=>
            {
                if(int.TryParse(value,out int number) && number>=0) app.PreviewSeed=number;
                seed.SetTextWithoutNotify(app.PreviewSeed.ToString());
            });
            Button(content,"NewStudioSeed","NEW SEED",.786f,.888f,.19f,.093f,() =>
            {
                app.PreviewSeed=System.Guid.NewGuid().GetHashCode() & int.MaxValue;
                Render();
            },Card);
            var film=PrematchVariantCatalog.Get(PrematchVariantId.GrandOpening);
            var panel=Panel(content,film.key,.023f,.12f,.954f,.69f,Card);
            Panel(panel,"Championship accent",0,.06f,.006f,.88f,Palette[1]);
            Text(panel,"Title",film.displayName,.035f,.68f,.9f,.23f,44).fontStyle=FontStyles.Bold;
            Text(panel,"Direction","Championship pool overview, individual athlete arrivals, team lineup, sportsmanship and opening sprint.",.035f,.30f,.68f,.31f,28,Muted);
            Button(panel,"Preview0","PLAY PRESENTATION",.69f,.12f,.28f,.24f,()=>app.Preview(film.id),Palette[0]);

        }
    }
}
#endif