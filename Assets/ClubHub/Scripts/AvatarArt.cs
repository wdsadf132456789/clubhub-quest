using UnityEngine;

namespace ClubHub
{
    // All details are in metres in head or torso space. Forward (+Z) is the front of the outfit.
    internal static class AvatarArt
    {
        static readonly int[] Shirts = { 0x4dccA8, 0x3373e8, 0xf7614d, 0x2e3357, 0xb387fc, 0xffc539,
            0xecf6ff, 0xbb2560, 0x11858c, 0x1b2233, 0x99de49, 0xff8030, 0x80e5ff, 0xce2447, 0x167849, 0x773ac4 };
        static readonly int[] Accents = { 0, 0x52f6dd, 0xffc946, 0xff659b, 0xf4f9ff, 0x20243a,
            0xa57aff, 0x346bf4, 0xc3ee4b, 0xff573f };
        static readonly int[] Skin = { 0xedb58a, 0xffdcc6, 0xf7c69e, 0xde9862, 0xbf7449, 0x9a563c,
            0x784132, 0x532c28, 0x83ccff, 0x85ecca, 0xc1acff };
        static readonly int[] Hair = { 0x282132, 0x63362a, 0xc95121, 0xfcc770, 0xd2dbec, 0xff73a4,
            0x509feb, 0x7143bd, 0x2fbfb5 };
        static readonly Color Ink = Rgb(0x17192b), White = Rgb(0xfafaff), Gold = Rgb(0xffc743),
            Pink = Rgb(0xff7190), Ice = Rgb(0x65f9f4);

        static Color Rgb(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        static Color Shade(Color c, float brightness) => new(c.r * brightness, c.g * brightness, c.b * brightness);

        static Color Accent(AvatarLook look, Color fallback) =>
            look[Wear.Accent] == 0 ? fallback : Rgb(Accents[look[Wear.Accent]]);

        public static void Head(AvatarMesh m, AvatarLook look)
        {
            Color skin = Rgb(Skin[look[Wear.Skin]]);
            m.Ball(Vector3.zero, new(.15f,.15f,.15f), skin, 0, 24, 16);
            for (int s = -1; s <= 1; s += 2)
            {
                m.Ball(new(s*.145f,-.008f,.007f), new(.022f,.032f,.024f), skin);
                m.Ball(new(s*.152f,-.009f,.023f), new(.012f,.02f,.008f), Shade(skin,.82f));
            }

            Hairstyle(m, look);
            Headwear(m, look);
            Expression(m, look, skin);
            Eyewear(m, look);
        }

        static void Hairstyle(AvatarMesh m, AvatarLook look)
        {
            int style = look[Wear.Hair];
            if (style == 0) return;
            Color c = Rgb(Hair[look[Wear.Tint]]), light = Color.Lerp(c, White, .12f);
            int hat = look[Wear.Hat];
            bool covered = hat is 1 or 2 or 3;
            m.Ball(new(0,.039f,-.047f), new(.158f,.131f,.126f), c, 0, 18, 12);
            for (int s = -1; s <= 1; s += 2)
                m.Ball(new(s*.13f,.043f,.036f), new(.027f,.062f,.052f), c, s * 12);
            if (!covered)
                m.Ball(new(0,.106f,-.009f), new(.146f,.071f,.146f), c, 0, 18, 10);

            float edge = covered ? .077f : .103f;
            switch (style)
            {
                case 1:
                    m.Ball(new(-.035f,edge,.105f), new(.112f,.038f,.04f), light, 20);
                    m.Ball(new(.088f,edge,.084f), new(.065f,.038f,.046f), c, -34);
                    break;
                case 2:
                    for (int i = 0; i < 12; ++i)
                    {
                        float a = i * Mathf.PI / 6;
                        float dx = Mathf.Sin(a), dz = Mathf.Cos(a);
                        float y = edge - .041f * (1 - dz) + .008f * (i % 2);
                        m.Ball(new(.131f*dx,y,.112f*dz), new(.05f,.043f,.051f), i % 3 == 2 ? light : c);
                    }
                    break;
                case 3:
                    m.Ball(new(0,-.015f,-.09f), new(.166f,.145f,.088f), c);
                    for (int s = -1; s <= 1; s += 2)
                        m.Ball(new(s*.136f,-.014f,.029f), new(.038f,.128f,.071f), c, s * 8);
                    m.Ball(new(0,edge,.111f), new(.106f,.03f,.032f), light);
                    break;
                case 4:
                    for (int i = -2; i <= 2; ++i)
                    {
                        float len = covered ? .028f : .073f;
                        m.Ball(new(i*.046f,edge+.016f,.105f-.009f*i*i),
                            new(.032f,len,.035f), i%2 == 0 ? light : c, -i*21f);
                    }
                    break;
                case 5:
                    for (int s = -1; s <= 1; s += 2)
                    {
                        m.Ball(new(s*.147f,covered?.02f:.122f,-.059f), new(.066f,.069f,.066f), c);
                        m.Ball(new(s*.108f,.068f,.085f), new(.029f,.055f,.036f), light, s*22);
                    }
                    break;
            }
        }

        static void Headwear(AvatarMesh m, AvatarLook look)
        {
            int hat = look[Wear.Hat];
            Color c = Accent(look, hat switch
            {
                1 => Rgb(0x3975e3), 2 => Rgb(0xcc476b), 3 => Rgb(0x35b994), 5 => Pink, 6 => Ice, _ => Gold
            });
            var dark = Shade(c, .64f);
            switch (hat)
            {
                case 1:
                    m.Ball(new(0,.099f,0), new(.17f,.101f,.169f), c, 0, 20, 12);
                    m.Band(new(0,.092f,0),.026f,.17f,.17f,c);
                    m.Ball(new(0,.085f,.133f), new(.138f,.013f,.107f),dark,0,20);
                    m.Dot(new(0,.2f,0),.013f,dark);
                    m.Star(new(0,.132f,.164f),.026f,4,White);
                    break;
                case 2:
                    m.Ball(new(0,.114f,0), new(.17f,.108f,.17f),c,0,20,12);
                    m.Band(new(0,.092f,0),.05f,.177f,.177f,dark,.995f);
                    m.Band(new(0,.08f,0),.008f,.179f,.179f,c);
                    m.Dot(new(0,.232f,0),.039f,White);
                    break;
                case 3:
                    m.Band(new(0,.142f,0),.09f,.162f,.162f,c,.85f);
                    m.Band(new(0,.119f,0),.022f,.166f,.166f,White,.97f);
                    m.Band(new(0,.088f,0),.039f,.211f,.211f,c,.77f);
                    break;
                case 4:
                    m.Band(new(0,.149f,0),.055f,.128f,.128f,c,1.08f);
                    m.Band(new(0,.135f,0),.01f,.132f,.132f,dark);
                    for (int i = 0; i < 8; ++i)
                    {
                        float a=i*Mathf.PI/4;
                        var p=new Vector3(.119f*Mathf.Sin(a),.177f,.119f*Mathf.Cos(a));
                        m.Band(p,.087f,.045f,.045f,c,.12f,8);
                        m.Dot(p+Vector3.up*.046f,.012f,White);
                    }
                    m.Star(new(0,.16f,.16f),.025f,4,Pink);
                    break;
                case 5:
                    for (int s = -1; s <= 1; s += 2)
                    {
                        m.Band(new(s*.111f,.153f,0),.139f,.063f,.049f,Ink,.1f,8);
                        m.Band(new(s*.111f,.154f,.016f),.098f,.043f,.045f,c,.045f,8);
                    }
                    break;
                case 6:
                    m.Arc(new(0,.009f,0),.176f,.183f,.015f,Ink,0,180);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        m.Ball(new(s*.166f,0,0),new(.04f,.074f,.067f),Ink);
                        m.Ball(new(s*.188f,0,0),new(.028f,.062f,.058f),c);
                        m.Ball(new(s*.206f,0,0),new(.014f,.043f,.04f),dark);
                    }
                    break;
                case 8:
                    for(int s=-1;s<=1;s+=2)
                    {
                        m.Ball(new(.08f*s,.238f,0),new(.048f,.142f,.039f),White,-s*13);
                        m.Ball(new(.08f*s,.24f,.024f),new(.031f,.112f,.021f),Pink,-s*13);
                    }
                    break;
                case 9:
                    m.Band(new(0,.134f,0),.09f,.166f,.163f,White,1.08f);
                    m.Band(new(0,.102f,0),.032f,.17f,.17f,Ink);
                    m.Ball(new(0,.09f,.14f),new(.14f,.011f,.085f),Ink);
                    m.Star(new(0,.143f,.177f),.036f,5,Gold);
                    break;
                case 10:
                    m.Band(new(0,.084f,0),.03f,.163f,.16f,dark);
                    for(int s=-1;s<=1;s+=2)
                    {
                        m.Stroke(new(.09f*s,.09f,0),new(.143f*s,.26f,0),.009f,Ink);
                        m.Dot(new(.143f*s,.26f,0),.038f,c);
                        m.Dot(new(.138f*s,.274f,.027f),.011f,White);
                    }
                    break;
                case 7:
                    m.Arc(new(0,.231f,0),.115f,.028f,.011f,c,0,360,26,10);
                    m.Star(new(.115f,.254f,.01f),.026f,4,White);
                    break;
            }
        }

        static void Expression(AvatarMesh m, AvatarLook look, Color skin)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * .052f;
                int eyes = look[Wear.Eyes];
                if (look[Wear.Glasses] is 0 or 3)
                {
                    if (eyes == 2 || (eyes == 1 && s == -1))
                        m.Arc(new(x,.012f,.144f),.018f,.012f,.005f,Ink,12,168,9);
                    else if (eyes == 3)
                    {
                        m.Star(new(x,.019f,.147f),.029f,5,Ink);
                        m.Star(new(x,.019f,.151f),.017f,5,Gold);
                    }
                    else if (eyes == 4)
                        m.Arc(new(x,.022f,.144f),.018f,.01f,.004f,Ink,192,348,9);
                    else
                    {
                        m.Ball(new(x,.018f,.14f),new(.014f,.02f,.01f),Ink);
                        m.Dot(new(x+.003f,.025f,.15f),.0042f,White);
                        if (eyes == 5)
                            m.Stroke(new(s*.03f,.032f,.148f),new(s*.072f,.051f,.131f),.005f,Ink);
                    }
                }
                switch (look[Wear.Detail])
                {
                    case 1:
                        for (int j = 0; j < 3; j++)
                            m.Dot(new(s*(.055f+.014f*j),-.032f+.01f*(j%2),.139f-.008f*j),
                                .0045f, Shade(skin,.54f));
                        break;
                    case 2:
                        m.Ball(new(s*.071f,-.032f,.124f),new(.024f,.012f,.013f),
                            Color.Lerp(skin,Pink,.72f));
                        break;
                    case 3:
                        m.Star(new(s*.078f,-.032f,.133f),.019f,4,Gold);
                        m.Star(new(s*.061f,-.045f,.137f),.009f,4,White);
                        break;
                    case 4:
                        for (int i = 0; i < 2; i++)
                            m.Stroke(new(s*.058f,-.022f-.014f*i,.138f-.003f*i),
                                new(s*.101f,-.03f-.014f*i,.109f-.004f*i),.0045f, Accent(look,Ink));
                        break;
                    case 5:
                        if (s == 1)
                        {
                            m.Ball(new(.068f,-.031f,.13f),new(.031f,.012f,.01f),White,-28);
                            m.Ball(new(.068f,-.031f,.14f),new(.009f,.01f,.002f),Pink,-28);
                        }
                        break;
                }
            }

            switch (look[Wear.Mouth])
            {
                case 0:
                    m.Arc(new(0,-.026f,.144f),.031f,.024f,.005f,Ink,201,339,12);
                    break;
                case 1:
                    m.Ball(new(0,-.048f,.142f),new(.037f,.024f,.009f),Ink);
                    m.Ball(new(0,-.04f,.148f),new(.031f,.011f,.006f),White);
                    m.Ball(new(0,-.062f,.148f),new(.017f,.006f,.005f),Pink);
                    break;
                case 2:
                    m.Stroke(new(-.018f,-.047f,.144f),new(.021f,-.04f,.145f),.005f,Ink);
                    break;
                case 3:
                    m.Ball(new(0,-.046f,.144f),new(.017f,.021f,.008f),Ink);
                    break;
                case 4:
                    for (int s = -1; s <= 1; s += 2)
                        m.Arc(new(s*.014f,-.032f,.146f),.014f,.013f,.004f,Ink,180,360,9);
                    break;
                case 5:
                    m.Arc(new(0,-.064f,.141f),.029f,.019f,.004f,Ink,26,154,10);
                    break;
            }
        }

        static void Eyewear(AvatarMesh m, AvatarLook look)
        {
            int style = look[Wear.Glasses];
            if (style == 0) return;
            Color frame = style == 2 ? Gold : style == 5 ? Accent(look,Gold) : Ink;
            m.Stroke(new(-.024f,.024f,.162f),new(.024f,.024f,.162f),.008f,frame);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = .056f * s;
                m.Stroke(new(.099f*s,.023f,.153f),new(.15f*s,.019f,.014f),.007f,frame);
                switch (style)
                {
                    case 6:
                        m.Ball(new(x,.019f,.156f),new(.056f,.048f,.022f),Ink);
                        m.Ball(new(x,.019f,.171f),new(.047f,.038f,.014f),Ice);
                        m.Arc(new(x,.019f,.178f),.052f,.042f,.007f,Accent(look,Gold));
                        m.Stroke(new(x-.024f,.02f,.186f),new(x,.04f,.186f),.004f,White);
                        break;
                    case 7:
                        m.Ball(new(x,.017f,.16f),new(.049f,.042f,.012f),Rgb(0x532c74));
                        m.Arc(new(x,.017f,.17f),.049f,.042f,.008f,Accent(look,Pink));
                        m.Stroke(new(x,.055f,.174f),new(.13f*s,.074f,.14f),.008f,Accent(look,Pink));
                        break;
                    case 3:
                        m.Arc(new(x,.019f,.157f),.042f,.041f,.005f,Accent(look,Ink));
                        break;
                    case 4:
                        m.Ball(new(0,.019f,.155f),new(.129f,.047f,.021f),Ink,0,20);
                        m.Ball(new(0,.019f,.171f),new(.117f,.031f,.01f),Accent(look,Ice),0,20);
                        m.Stroke(new(-.092f,.027f,.18f),new(.044f,.027f,.182f),.004f,White);
                        return;
                    case 5:
                        m.Star(new(x,.019f,.16f),.063f,5,frame,.6f);
                        m.Star(new(x,.019f,.17f),.047f,5,Ink,.61f);
                        break;
                    default:
                        m.Ball(new(x,.02f,.157f), new(.053f,.036f,.013f),frame,s*8,16);
                        m.Ball(new(x,.02f,.163f), new(.047f,.03f,.012f),
                            style == 1 ? Rgb(0x121a31) : Rgb(0x9b551b),s*8,16);
                        m.Stroke(new(x-.022f,.014f,.175f),new(x-.005f,.036f,.174f),.003f,
                            style == 1 ? Rgb(0x677fa8) : Rgb(0xffdf7e));
                        break;
                }
            }
        }

        public static void Body(AvatarMesh m, AvatarLook look)
        {
            Color baseColor = Rgb(Shirts[look[Wear.Shirt]]), trim = Accent(look,White), shade = Shade(baseColor,.68f);
            int style = look[Wear.Style];
            // Rounded shoulders and hem, with a continuous tapered midsection for stripes.
            m.Ball(new(0,.122f,0), new(.218f,.146f,.136f),baseColor,0,24,12);
            m.Band(Vector3.zero,.26f,.194f,.121f,baseColor,1.123f,24);
            m.Ball(new(0,-.128f,0), new(.194f,.148f,.121f),baseColor,0,24,12);
            m.Band(new(0,.249f,0),.026f,.107f,.086f,style == 0 ? shade : trim,.88f);
            if (style != 0)
                m.Band(new(0,-.185f,0),.029f,.19f,.12f,style == 1 ? shade : trim,1.03f,24);
            switch (style)
            {
                case 1:
                    m.Ball(new(0,.191f,-.076f),new(.211f,.104f,.108f),shade);
                    m.Ball(new(0,-.1f,.113f),new(.124f,.076f,.023f),shade);
                    m.Ball(new(0,-.095f,.119f),new(.113f,.059f,.021f),baseColor);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        m.Stroke(new(.04f*s,.231f,.08f),new(.054f*s,.165f,.136f),.006f,trim);
                        m.Stroke(new(.054f*s,.165f,.136f),new(.05f*s,.06f,.139f),.006f,trim);
                        m.Dot(new(.05f*s,.06f,.139f),.009f,trim);
                    }
                    break;
                case 2:
                    for (int s = -1; s <= 1; s += 2)
                    {
                        m.Ball(new(.172f*s,.112f,0),new(.075f,.114f,.113f),trim,s*16);
                        m.Stroke(new(.078f*s,.234f,.08f),new(0,.154f,.137f),.016f,trim);
                    }
                    m.Stroke(new(0,.15f,.139f),new(0,-.18f,.12f),.013f,shade);
                    for (int i = 0; i < 5; i++)
                        m.Dot(new(0,.115f-i*.064f,.149f-.004f*i),.009f,White);
                    break;
                case 3:
                    for (int i=-1; i<=1; ++i)
                        m.Band(new(0,.102f*i,0),.049f,.206f+.0096f*i,.129f+.006f*i,trim,1.026f,24);
                    break;
                case 4:
                    m.Band(new(0,-.102f,0),.049f,.201f,.127f,Ink,1.023f,24);
                    m.Ball(new(0,-.102f,.13f),new(.052f,.036f,.013f),trim);
                    m.Ball(new(0,-.102f,.141f),new(.038f,.02f,.01f),Ink);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        m.Ball(new(.163f*s,.154f,0),new(.074f,.086f,.122f),shade);
                        m.Stroke(new(s*.093f,.226f,.083f),new(s*.12f,.137f,.121f),.014f,trim);
                        m.Stroke(new(s*.12f,.137f,.121f),new(s*.053f,-.086f,.128f),.014f,trim);
                    }
                    break;
                case 6:
                    for(int s=-1;s<=1;s+=2)
                    {
                        m.Stroke(new(.175f*s,.16f,.093f),new(0,.055f,.139f),.021f,trim);
                        m.Stroke(new(.16f*s,.105f,.093f),new(0,.005f,.135f),.009f,Ink);
                    }
                    m.Band(new(0,-.116f,0),.046f,.20f,.126f,Ink);
                    break;
                case 7:
                    m.Band(new(0,.213f,0),.055f,.156f,.115f,Ink);
                    m.Stroke(new(0,-.16f,.124f),new(0,.22f,.13f),.009f,trim);
                    for(int s=-1;s<=1;s+=2)
                        m.Ball(new(.15f*s,.12f,.079f),new(.042f,.124f,.043f),Ink,s*16);
                    break;
                case 5:
                    for (int s = -1; s<=1; s+=2)
                    {
                        m.Ball(new(s*.064f,.174f,.097f),new(.041f,.12f,.039f),trim,-s*44);
                        m.Stroke(new(s*.124f,.202f,.12f),new(0,.083f,.147f),.007f,White);
                    }
                    m.Band(new(0,-.127f,0),.017f,.198f,.124f,trim,1.01f);
                    break;
            }
            Badge(m,look[Wear.Badge], Accent(look,Gold));
            Neckwear(m,look);
            Pack(m,look,baseColor,trim);
        }

        static void Badge(AvatarMesh m, int design, Color trim)
        {
            if (design == 0) return;
            Vector3 p = new(.104f,.052f,.126f);
            m.Ball(p,new(.054f,.055f,.017f),Ink,0,18);
            p.z += .016f;
            m.Arc(p,.049f,.049f,.003f,White);
            p.z += .004f;
            switch (design)
            {
                case 1:
                    m.Stroke(p+new Vector3(.012f,.034f,0),p+new Vector3(-.018f,0,0),.009f,trim);
                    m.Stroke(p+new Vector3(-.018f,0,0),p+new Vector3(.018f,0,0),.008f,trim);
                    m.Stroke(p+new Vector3(.018f,0,0),p+new Vector3(-.012f,-.034f,0),.009f,trim);
                    break;
                case 2:
                    for (int s = -1; s <= 1; s += 2)
                        m.Ball(p+Vector3.right*.011f*s,new(.019f,.035f,.008f),Pink,-s*38);
                    break;
                case 3:
                    m.Dot(p,.025f,trim);
                    m.Arc(p,.041f,.012f,.004f,Ice,0,360,18,24);
                    break;
                case 4:
                    m.Star(p,.043f,5,trim);
                    break;
                case 5:
                    for (int i = 0; i < 6; i++)
                        m.Dot(p+Quaternion.Euler(0,0,i*60)*Vector3.up*.024f,.014f,White);
                    m.Dot(p+Vector3.forward*.005f,.016f,Gold);
                    break;
            }
        }

        static void Neckwear(AvatarMesh m, AvatarLook look)
        {
            Color c = Accent(look,look[Wear.Neck] == 3 ? Gold : Rgb(0xef456c));
            switch (look[Wear.Neck])
            {
                case 1:
                    for (int s = -1; s <= 1; s += 2)
                        m.Ball(new(s*.044f,.201f,.129f),new(.049f,.034f,.015f),c,s*19);
                    m.Dot(new(0,.201f,.142f),.027f,Shade(c,.72f));
                    break;
                case 2:
                    m.Ball(new(0,.231f,0),new(.169f,.058f,.144f),c);
                    m.Ball(new(-.077f,.129f,.141f),new(.037f,.144f,.017f),Shade(c,.87f),-16);
                    m.Ball(new(-.102f,.037f,.157f),new(.03f,.008f,.004f),White,-16);
                    break;
                case 3:
                    for (int s = -1; s <= 1; s += 2)
                    {
                        m.Stroke(new(.11f*s,.207f,.073f),new(.062f*s,.133f,.145f),.006f,c);
                        m.Stroke(new(.062f*s,.133f,.145f),new(0,.079f,.149f),.006f,c);
                    }
                    m.Ball(new(0,.049f,.147f),new(.038f,.038f,.012f),c);
                    m.Star(new(0,.049f,.16f),.025f,4,White);
                    break;
                case 4:
                    m.Ball(new(0,.18f,.14f),new(.032f,.037f,.015f),Shade(c,.76f));
                    m.Ball(new(0,.043f,.145f),new(.03f,.126f,.012f),c);
                    break;
            }
        }

        static void Pack(AvatarMesh m, AvatarLook look, Color main, Color trim)
        {
            int pack = look[Wear.Pack];
            if (pack == 0) return;
            Color c = Accent(look,Gold);
            if (pack != 3)
                for (int s = -1; s <= 1; s += 2)
                    m.Ball(new(s*.146f,.149f,0),new(.034f,.117f,.129f),Ink,s*16);
            if (pack == 1)
            {
                m.Ball(new(0,.025f,-.148f),new(.175f,.223f,.091f),Shade(main,.67f));
                m.Ball(new(0,-.04f,-.224f),new(.139f,.096f,.043f),main);
                m.Stroke(new(-.113f,-.008f,-.259f),new(.113f,-.008f,-.259f),.007f,c);
                m.Ball(new(0,.107f,-.222f),new(.051f,.027f,.013f),trim);
            }
            else if(pack==4)
            {
                for(int s=-1;s<=1;s+=2)
                {
                    m.Ball(new(.078f*s,.012f,-.175f),new(.073f,.22f,.075f),Gold);
                    m.Band(new(.078f*s,.19f,-.175f),.08f,.043f,.043f,Ink);
                    foreach(float y in new[]{-.086f,.095f})
                        m.Band(new(.078f*s,y,-.175f),.046f,.073f,.078f,Ink);
                }
            }
            else if (pack == 2)
            {
                m.Ball(new(0,.007f,-.146f),new(.166f,.166f,.072f),Ink);
                for (int s = -1; s <= 1; s += 2)
                {
                    m.Ball(new(.157f*s,.019f,-.182f),new(.072f,.227f,.073f),trim);
                    m.Band(new(.157f*s,.034f,-.182f),.077f,.074f,.074f,Ink);
                    m.Band(new(.157f*s,-.151f,-.182f),.075f,.078f,.078f,Ink,.8f);
                    m.Ball(new(.157f*s,-.214f,-.182f),new(.048f,.088f,.048f),Ice);
                }
            }
            else
                for (int s = -1; s <= 1; s += 2)
                    for (int i = 0; i < 4; ++i)
                        m.Ball(new((.205f-i*.018f)*s,.128f-i*.061f,-.164f-i*.006f),
                            new(.071f,.223f-i*.027f,.032f),Color.Lerp(White,trim,.17f*i),-s*(47+2*i));
        }
    }
}
