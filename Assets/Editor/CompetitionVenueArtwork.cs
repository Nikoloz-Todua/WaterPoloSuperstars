using UnityEngine;

namespace ToduStudios.WaterPolo.Editor
{
    public sealed partial class CompetitionVenueSetup
    {
        // The two channels carry cobalt and cyan ink coverage. Materials supply the print palette.
        static Texture2D GeometricAtlas()
        {
            const int width=512,height=128,columns=4,rows=2;
            var texture=new Texture2D(width*columns,height*rows,TextureFormat.RGBA32,true,true)
            {
                name="Aquatic Series geometric ink atlas",wrapMode=TextureWrapMode.Clamp,
                filterMode=FilterMode.Trilinear,anisoLevel=4
            };
            var pixels=new Color32[width*height*columns*rows];
            for(int design=0;design<columns*rows;design++)
            for(int y=0;y<height;y++)
            for(int x=0;x<width;x++)
            {
                float u=Mathf.Clamp01((x/(width-1f)-.017f)/.966f);
                float v=Mathf.Clamp01((y/(height-1f)-.039f)/.922f);
                var ink=Compose(design,u,v);
                int offset=(design/columns*height+y)*width*columns+design%columns*width+x;
                pixels[offset]=new Color32(Channel(ink.x),Channel(ink.y),0,255);
            }
            texture.SetPixels32(pixels);
            texture.Apply(true,true);
            return texture;
        }

        static byte Channel(float value) => (byte)Mathf.RoundToInt(Mathf.Clamp01(value)*255f);
        static float Edge(float distance) => 1f-Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.009f,.009f,distance));
        static float Disk(float x,float y,float a,float b,float radius) => Edge(Vector2.Distance(new Vector2(x,y),new Vector2(a,b))-radius);
        static float Ring(float x,float y,float a,float b,float radius,float weight) =>
            Edge(Mathf.Abs(Vector2.Distance(new Vector2(x,y),new Vector2(a,b))-radius)-weight);
        static float Stripe(float value,float center,float radius) => Edge(Mathf.Abs(value-center)-radius);

        // Large solid pieces and straight joins keep small ribbon views readable.
        static Vector2 Compose(int design,float u,float y)
        {
            float x=u*4f;
            float light=Mathf.SmoothStep(0,1,Mathf.Clamp01(.66f*y+.32f*u));
            var navy=new Vector2(.025f+.13f*light,0);
            var cobalt=new Vector2(.68f+.30f*light,0);
            var azure=new Vector2(1,.30f+.22f*light);
            var cyan=new Vector2(.91f,.64f+.28f*light);
            var ink=Vector2.Lerp(cobalt,azure,Mathf.SmoothStep(0,1,u));
            switch(design)
            {
                case 0:
                    ink=Vector2.Lerp(ink,cyan,Edge(2.32f-x)*Edge(x-3.55f));
                    ink=Vector2.Lerp(ink,navy,Edge(y-.46f)*Edge(x-1.34f));
                    ink=Vector2.Lerp(ink,Vector2.Lerp(azure,navy,Edge(.54f-y)),Disk(x,y,.96f,.54f,.36f));
                    ink=Vector2.Lerp(ink,navy,Disk(x,y,1.76f,.54f,.36f));
                    ink=Arch(ink,x,y,3.12f,.24f,.69f,navy,azure,cyan);
                    break;
                case 1:
                    ink=Vector2.Lerp(cyan,cobalt,Edge(x-1.92f));
                    ink=Arch(ink,x,y,.95f,.22f,.73f,navy,cobalt,azure);
                    ink=Vector2.Lerp(ink,navy,Edge(2.15f-x)*Edge(x-2.48f));
                    ink=Vector2.Lerp(ink,Vector2.Lerp(navy,azure,Edge(x-3.32f)),Disk(x,y,3.32f,.60f,.37f));
                    break;
                case 2:
                    ink=Vector2.Lerp(ink,navy,Edge(x-.85f));
                    float stripe=Stripe(Mathf.Repeat(y,.175f),.055f,.030f);
                    ink=Vector2.Lerp(ink,azure,stripe*Edge(.85f-x)*Edge(x-2.77f));
                    ink=Vector2.Lerp(ink,navy,Edge(2.77f-x));
                    float disc=Disk(x,y,3.38f,.49f,.47f);
                    var wedge=Vector2.Lerp(azure,cyan,Edge(Mathf.Abs(x-3.38f)-Mathf.Abs(y-.49f)));
                    ink=Vector2.Lerp(ink,wedge,disc);
                    ink=Vector2.Lerp(ink,cobalt,Ring(x,y,3.38f,.49f,.29f,.042f));
                    break;
                case 3:
                    ink=Vector2.Lerp(ink,navy,Edge(x-1.24f));
                    ink=Vector2.Lerp(ink,cyan,Disk(x,y,1.23f,.45f,.62f)*Edge(x-1.23f));
                    ink=Vector2.Lerp(ink,cobalt,Disk(x,y,1.23f,.45f,.62f)*Edge(1.23f-x));
                    ink=Vector2.Lerp(ink,navy,Edge(2.04f-x)*Edge(x-2.62f)*Edge(y-.51f));
                    ink=Arch(ink,x,y,3.39f,.15f,.58f,navy,azure,cyan);
                    break;
                case 4:
                    ink=Vector2.Lerp(ink,cyan,Edge(x-1.43f));
                    ink=Vector2.Lerp(ink,navy,Disk(x,y,.53f,.59f,.47f));
                    ink=Vector2.Lerp(ink,azure,Disk(x,y,.53f,.59f,.47f)*Edge(y-.59f));
                    ink=Vector2.Lerp(ink,navy,Edge(1.43f-x)*Edge(x-2.41f));
                    ink=Vector2.Lerp(ink,cyan,Disk(x,y,3.30f,.50f,.48f)*Edge(.50f-y));
                    ink=Vector2.Lerp(ink,navy,Disk(x,y,3.30f,.50f,.48f)*Edge(y-.50f));
                    break;
                case 5:
                    ink=Vector2.Lerp(ink,navy,Edge(x-1.28f));
                    ink=Vector2.Lerp(ink,azure,Disk(x,y,.63f,.22f,.67f)*Edge(y-.73f));
                    ink=Vector2.Lerp(ink,cyan,Disk(x,y,.63f,.22f,.42f)*Edge(y-.73f));
                    ink=Vector2.Lerp(ink,navy,Edge(2.08f-x)*Edge(x-2.64f)*Edge(y-.58f));
                    ink=Arch(ink,x,y,3.65f,.34f,.64f,navy,cobalt,cyan);
                    break;
                case 7:
                    ink=Arch(navy,x,y,.08f,.22f,.76f,cobalt,azure,cyan);
                    ink=Arch(ink,x,y,3.92f,.22f,.76f,cobalt,azure,cyan);
                    return Vector2.Lerp(ink,cyan,GoalLettering(4f-x,y));
            }
            float dots=Disk(Mathf.Repeat(x,.125f),Mathf.Repeat(y,.125f),.0625f,.0625f,.012f);
            if(design==0)
                ink=Vector2.Lerp(ink,navy,dots*Edge(2.35f-x)*Edge(x-2.74f)*Edge(y-.37f));
            else if(design==4)
                ink=Vector2.Lerp(ink,navy,dots*Edge(.96f-x)*Edge(x-1.42f)*Edge(y-.66f));
            float margins=Mathf.Max(Edge(y-.044f),Edge(.955f-y));
            return Vector2.Lerp(ink,navy,margins);
        }

        static Vector2 Arch(Vector2 ink,float x,float y,float center,float spring,float radius,
            Vector2 outer,Vector2 middle,Vector2 inner)
        {
            float distance=new Vector2(x-center,Mathf.Max(0,y-spring)).magnitude;
            ink=Vector2.Lerp(ink,outer,Edge(distance-radius));
            ink=Vector2.Lerp(ink,middle,Edge(distance-radius*.77f));
            return Vector2.Lerp(ink,inner,Edge(distance-radius*.52f));
        }

        // Compact block lettering, authored with the event slate. The game score and timing remain separate.
        static readonly int[,] GoalGlyphs =
        {
            {14,17,16,23,17,17,14},
            {14,17,17,17,17,17,14},
            {14,17,17,31,17,17,17},
            {16,16,16,16,16,16,31}
        };

        static float GoalLettering(float x,float y)
        {
            float column=(x-1.05f)/.083f;
            float row=(.829f-y)/.094f;
            if(column<0 || column>=23 || row<0 || row>=7) return 0;
            int offset=(int)column%6;
            return offset<5 && (GoalGlyphs[(int)column/6,(int)row] & (16>>offset))!=0 ? 1 : 0;
        }
    }
}
