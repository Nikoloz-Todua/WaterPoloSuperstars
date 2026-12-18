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
            foreach(var film in PrematchVariantCatalog.All)
            {
                int id=(int)film.id;
                var panel=Panel(content,film.key,.023f+(id%2)*.486f,.47f-(id/2)*.429f,.466f,.393f,Card);
                var accent=Palette[id];
                Panel(panel,"Index rim",0,.06f,.006f,.88f,accent);
                Text(panel,"Index",$"0{id+1}     /     ~{new[]{64,54,66,67}[id]} SEC",.035f,.73f,.44f,.21f,22,Cyan);
                Text(panel,"Title",film.displayName,.035f,.505f,.926f,.24f,32).fontStyle=FontStyles.Bold;
                Text(panel,"Direction",film.direction,.035f,.10f,.635f,.35f,22,Muted);
                Button(panel,"Preview"+id,"PLAY",.71f,.11f,.25f,.30f,()=>app.Preview(film.id),Palette[0]);
#if UNITY_EDITOR
                var still=UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Editor/PresentationStills/"+film.key+".jpg");
                if(still!=null)
                {
                    var art=Rect(panel,"Scene still",.50f,.735f,.46f,.25f).gameObject.AddComponent<UnityEngine.UI.RawImage>();
                    art.texture=still;
                    art.raycastTarget=false;
                    var fit=art.gameObject.AddComponent<UnityEngine.UI.AspectRatioFitter>();
                    fit.aspectMode=UnityEngine.UI.AspectRatioFitter.AspectMode.HeightControlsWidth;
                    fit.aspectRatio=(float)still.width/still.height;
                    art.rectTransform.pivot=new Vector2(1,.5f);
                }
#endif
            }
        }
    }
}
#endif