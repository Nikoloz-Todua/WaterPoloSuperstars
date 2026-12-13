using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine.Rendering;
using UnityEngine;

namespace ToduStudios.WaterPolo.Editor
{
    internal sealed class ChampionshipSpectatorMesh
    {
        static readonly Color[] Wardrobe = Palette(
            "335987", "535C69", "C2B6A0", "4A6A64", "937265", "253748",
            "847B8E", "6D4D49", "376D86", "C1C8C9", "827150", "536879");
        static readonly Color[] BlueSupport = Palette("1166B0", "25578C", "2F82B1", "114778", "2C637D");
        static readonly Color[] WhiteSupport = Palette("EBE7DB", "C7D4D7", "89949B", "D7D7CD", "9AABB7");
        static readonly Color[] Complexion = Palette("E2AA83", "D09A73", "B7815C", "8D5840", "624039", "F0C3A4");
        static readonly Color[] Hair = Palette("201C23", "342821", "4C3025", "745138", "A38663", "646363");
        static readonly Color[] Pants = Palette("26323D", "35445A", "4A4B51", "665D51", "344751");

        [StructLayout(LayoutKind.Sequential)]
        struct SpectatorVertex
        {
            public Vector3 Position;
            public Color32 Normal, Color, LocalPart, Orientation, Profile;
        }

        readonly List<SpectatorVertex> vertices = new List<SpectatorVertex>();
        readonly List<int> indices = new List<int>();
        Bounds bounds;

        Vector3 origin;
        Quaternion rotation;
        Vector4 orientation, profile;
        float scale, standing, lean;

        static Color[] Palette(params string[] values) => Array.ConvertAll(values, value =>
        {
            ColorUtility.TryParseHtmlString("#" + value, out Color color);
            return color.linear;
        });

        public void Add(Vector3 seat, Quaternion facing, int tier, bool detailed, int sectionSide, System.Random random,
            ChampionshipSpectatorMesh lowDetail = null)
        {
            float Next() => (float)random.NextDouble();
            Color Pick(Color[] palette) => palette[random.Next(palette.Length)];
            int team = Next() < .76f ? sectionSide : 1 - sectionSide;
            bool supporter = Next() < .62f;
            var shirt = Pick(supporter ? (team == 0 ? BlueSupport : WhiteSupport) : Wardrobe);
            var skin = Pick(Complexion);
            var hair = Pick(Hair);
            var trousers = Pick(Pants);
            float build = Mathf.Lerp(.83f, 1.12f, Next());
            standing = Next() < (tier == 0 ? .065f : .035f) ? .41f : 0f;
            scale = Mathf.Lerp(.83f, 1.15f, Next());
            lean = Mathf.Lerp(-.07f, .14f, Next());
            rotation = facing * Quaternion.Euler(0, Mathf.Lerp(-16, 16, Next()), 0);
            origin = seat + facing * new Vector3(Mathf.Lerp(-.047f, .047f, Next()), 0,
                Mathf.Lerp(-.035f, .065f, Next()));
            var right = rotation * Vector3.right;
            orientation = new Vector4(right.x, right.z, Next(), team);
            profile = new Vector4(detailed ? 1 : 0, standing, Next(), scale);
            float chestWidth = .39f * build;
            float legsDepth = standing > 0 ? .11f : .25f;
            if (lowDetail != null)
            {
                lowDetail.origin = origin;
                lowDetail.rotation = rotation;
                lowDetail.orientation = orientation;
                lowDetail.profile = profile;
                lowDetail.profile.x = 0;
                lowDetail.scale = scale;
                lowDetail.standing = standing;
                lowDetail.lean = lean;
                lowDetail.AddCoarse(chestWidth, shirt, skin, hair, trousers, tier == 0);
            }
            if (!detailed)
            {
                AddCoarse(chestWidth, shirt, skin, hair, trousers, tier == 0);
                return;
            }

            Oval(new Vector3(0, .82f + standing, .013f + lean), new Vector3(chestWidth, .57f, .285f), shirt,
                8, 4, tailored: true);
            Oval(new Vector3(0, 1.09f + standing, lean * 1.3f), new Vector3(.105f, .15f, .11f), skin, 6, 2);
            float headWidth = Mathf.Lerp(.183f,.223f,orientation.z);
            float headDepth = .205f + .019f * orientation.z;
            float headZ = .014f + lean * 1.45f;
            Oval(new Vector3(0,1.23f + standing,headZ), new Vector3(headWidth,.258f,headDepth), skin,
                10, 5, crown:hair, face:true);
            Oval(new Vector3(0,1.215f + standing,headZ + headDepth * .5f), new Vector3(.041f,.054f,.048f), skin*.94f,5,2);
            if (orientation.z > .24f)
            {
                float eyeZ=headZ + headDepth * .45f + .003f;
                for(int side=-1;side<=1;side+=2) Eye(side*headWidth*.217f,1.253f+standing,eyeZ,skin*.53f);
            }
            bool longSleeves = Next() < .48f;
            for (int arm = -1; arm <= 1; arm += 2)
            {
                float part = arm < 0 ? 4 : 3;
                var shoulder = new Vector3(arm * chestWidth * .42f, .99f + standing, lean);
                var elbow = new Vector3(arm * chestWidth * .65f, .68f + standing, .095f + lean);
                var hand = new Vector3(arm * chestWidth * .37f, .588f + standing + Next() * .10f, .29f + lean);
                Limb(shoulder, elbow, .133f, shirt, part);
                Limb(elbow, hand, .096f, longSleeves ? shirt * .88f : skin, part);
                Oval(hand, new Vector3(.086f, .079f, .102f), skin, 5, 2, part);

                var hip = new Vector3(arm * .095f, .54f + standing, -.035f);
                var knee = new Vector3(arm * .10f, .425f + standing * .39f, legsDepth + .055f);
                var ankle = new Vector3(arm * .11f, .075f, legsDepth + .105f);
                Limb(hip, knee, .157f, trousers, 1);
                Limb(knee, ankle, .12f, trousers * .85f, 2);
                Oval(ankle + new Vector3(0, -.005f, .038f), new Vector3(.133f, .115f, .23f), trousers * .51f, 6, 2);
            }

            if (supporter && Next() < .10f)
                Flag(team, .59f + standing, .34f + lean, shirt);
            else if (supporter && Next() < .30f)
            {
                Oval(new Vector3(0, 1.016f + standing, lean + .09f), new Vector3(.26f, .085f, .17f),
                    team == 0 ? WhiteSupport[0] : BlueSupport[1], 7, 2);
            }
        }

        void AddCoarse(float chestWidth, Color shirt, Color skin, Color hair, Color trousers, bool legs)
        {
            Oval(new Vector3(0, .86f + standing, .025f + lean), new Vector3(chestWidth, .66f, .34f), shirt, 5, 3);
            Oval(new Vector3(0, 1.26f + standing, lean * 1.5f), new Vector3(.20f, .26f, .21f), skin, 5, 3, crown: hair);
            if (legs)
                Oval(new Vector3(0, .49f + standing * .4f, standing > 0 ? .11f : .25f),
                    new Vector3(.34f, .23f, .38f), trousers, 5, 2, 1);
        }

        void Flag(int team, float y, float z, Color shirt)
        {
            var accent = team == 0 ? BlueSupport[2] : WhiteSupport[0];
            Limb(new Vector3(.14f, y - .18f, z), new Vector3(.14f, y + .38f, z), .027f, WhiteSupport[2], 5);
            for (int i = 0; i < 3; i++)
            {
                float x1 = .14f + i * .104f, x2 = x1 + .104f;
                float z1 = z + .028f * Mathf.Sin(i * 2), z2 = z + .028f * Mathf.Sin((i + 1) * 2);
                Quad(new Vector3(x1, y + .36f, z1), new Vector3(x2, y + .34f, z2),
                    new Vector3(x2, y + .155f, z2), new Vector3(x1, y + .15f, z1),
                    i == 1 ? (team == 0 ? WhiteSupport[0] : BlueSupport[1]) : Color.Lerp(accent, shirt, .13f), 5);
            }
        }

        void Limb(Vector3 a, Vector3 b, float width, Color color, float part)
        {
            var axis = b - a;
            Oval((a + b) * .5f, new Vector3(width, axis.magnitude + width * .47f, width),
                color, 6, 3, part, Quaternion.FromToRotation(Vector3.up, axis));
        }

        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color, float part)
        {
            foreach (float sign in new[] {-1f, 1f})
            {
                int first = vertices.Count;
                var normal = Vector3.back * sign;
                Vertex(a, normal, color, part); Vertex(b, normal, color, part);
                Vertex(c, normal, color, part); Vertex(d, normal, color, part);
                if (sign > 0) { Triangle(first, first + 1, first + 2); Triangle(first, first + 2, first + 3); }
                else { Triangle(first, first + 2, first + 1); Triangle(first, first + 3, first + 2); }
            }
        }

        void Eye(float x,float y,float z,Color shade)
        {
            int start=vertices.Count;
            Vertex(new Vector3(x-.012f,y,z-.002f),Vector3.forward,shade,0);
            Vertex(new Vector3(x+.011f,y-.002f,z-.001f),Vector3.forward,shade,0);
            Vertex(new Vector3(x,y+.005f,z+.002f),Vector3.forward,shade,0);
            Triangle(start,start+1,start+2);
        }

        void Oval(Vector3 center, Vector3 size, Color body, int sides, int rings,
            float part = 0, Quaternion localRotation = default, Color? crown = null,
            bool face = false, bool tailored = false)
        {
            if (localRotation == default) localRotation = Quaternion.identity;
            int top = vertices.Count;
            AddPoint(Vector3.up, crown ?? body);
            for (int j = 1; j < rings; j++)
            {
                float vertical = Mathf.PI * j / rings;
                for (int i = 0; i < sides; i++)
                {
                    float angle = Mathf.PI * 2 * i / sides;
                    var direction = new Vector3(Mathf.Sin(vertical) * Mathf.Cos(angle), Mathf.Cos(vertical),
                        Mathf.Sin(vertical) * Mathf.Sin(angle));
                    bool isHair = crown.HasValue && (face
                        ? j == 1 || j == 2 && direction.z < Mathf.Lerp(-.10f,.43f,orientation.z) ||
                          j == 3 && direction.z < -.56f && orientation.z > .45f
                        : j == 1 && direction.z < .50f || j == 2 && direction.z < -.24f);
                    Color tint = isHair ? crown.Value : body;
                    if(tailored && j==1) tint = Color.Lerp(tint,tint*.66f,direction.z>.29f?.54f:.2f);
                    AddPoint(direction,tint);
                }
            }
            int bottom = vertices.Count;
            AddPoint(Vector3.down, body * .77f);
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                Triangle(top, top + 1 + next, top + 1 + i);
                for (int j = 0; j < rings - 2; j++)
                {
                    int a = top + 1 + j * sides;
                    Triangle(a + i, a + next, a + sides + i);
                    Triangle(a + next, a + sides + next, a + sides + i);
                }
                Triangle(bottom, bottom - sides + i, bottom - sides + next);
            }

            void AddPoint(Vector3 direction, Color color)
            {
                var shape = Vector3.Scale(direction, size * .5f);
                if(tailored)
                {
                    shape.x *= Mathf.Lerp(.80f,1.35f,Mathf.InverseLerp(-.6f,.72f,direction.y));
                    if(direction.y < -.72f) shape.y *= .96f;
                }
                if(face)
                {
                    shape.x *= 1f-.16f*Mathf.Max(0,-direction.y);
                    shape.z += Mathf.Max(0,direction.z)*Mathf.Max(0,-direction.y)*.015f;
                }
                var normal = new Vector3(direction.x / size.x, direction.y / size.y, direction.z / size.z).normalized;
                Vertex(center + localRotation * shape, localRotation * normal, color * Mathf.Lerp(.78f, 1f, .5f + direction.y * .5f), part);
            }
        }

        void Vertex(Vector3 p, Vector3 normal, Color color, float part)
        {
            var position = origin + rotation * (p * scale);
            var n = rotation * normal;
            if (vertices.Count == 0) bounds = new Bounds(position, Vector3.zero);
            else bounds.Encapsulate(position);
            vertices.Add(new SpectatorVertex
            {
                Position = position,
                Normal = Pack(n.x * .5f + .5f, n.y * .5f + .5f, n.z * .5f + .5f, 0),
                Color = color,
                LocalPart = Pack(p.x + .5f, p.y * .5f, p.z + .5f, part / 5f),
                Orientation = Pack(orientation.x * .5f + .5f, orientation.y * .5f + .5f,
                    orientation.z, orientation.w),
                Profile = Pack(profile.x, profile.y / .41f, profile.z, (profile.w - .83f) / .32f)
            });
        }

        static Color32 Pack(float x, float y, float z, float w) => new Color(x, y, z, w);

        void Triangle(int a, int b, int c)
        {
            indices.Add(a); indices.Add(b); indices.Add(c);
        }

        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name };
            if (vertices.Count > ushort.MaxValue) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertexBufferParams(vertices.Count,
                new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
                new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.UNorm8, 4),
                new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.UNorm8, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.UNorm8, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord2, VertexAttributeFormat.UNorm8, 4));
            mesh.SetVertexBufferData(vertices, 0, 0, vertices.Count);
            mesh.SetTriangles(indices, 0, false);
            bounds.Expand(new Vector3(.75f, 1.7f, .75f));
            mesh.bounds = bounds;
            return mesh;
        }
    }
}
