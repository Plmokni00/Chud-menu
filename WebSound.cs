using UnityEngine;

namespace Chud.UI;

internal static class WebSound
{
    public const int Rate = 44100;

    private const float Frame = 0.006f, Lowest = 120f, Highest = 15500f, Narrow = 6f;

    private static readonly string[] Thwip =
    {
        "FOXUUQSTVQRSR0NL0NIMM0DJGFHI0FFGBGH=?F:IGH00EC>JB7?@HLICHAA00?HJJDBG;>CIMKFMQPLE=??GFBIG6",
        "000000E00E0Q0L00MH00@>D008F900>0000E500000000000>0?000000A00;8000000000000090H0;00>00F0A4",
        "0000002H0E0F0@00I0000B>00B:?@000060010=000300000004000000808000000000000000D0H0000000000<",
        "00000060080H0G00E0000=@00300;000000430000000000000000000060000000000000000060E00000000000",
        "000000D0J30K0K00?I00E7B0000085B0000D8000000000003000000@00?0A4000000000000000E0000000;000",
        "9B0I0AP0FI0J0B0@J0=A??A0AB?0D<?00?;:<00000000300:0;000<=0150000000;0<<0<000BEK=008398?00<",
        "B00I00Q0000MIFNC091E00A0?0000?B000BA=0000@0000000?;=00B@?1;0>;000000<=7C00>0JK1602470=000",
        "00O0K000000PLJHH000900@0G0000>0;006<@>>00;0000700909@005>:20;>5;000;A0<000:CE50@8:0000090",
        "?DP0RG0HKP0QKJK>0BBF00@0EB@HED0A000@@9?:00<00050=000??<8><:0<>?00>6700000048@0=0000030090",
        "B000TTP0SORE000H0F0HDGD00C0EEFC0JEDB>00=00>C<00?00090B:200B@:<=>00000000=000CD8080000000@",
        "DK0NSTSHNLN0O0CMIH0B0IHIGGF0C0@ADEDF:900CD0F=;=E00090=0>A00000000000ED@@0A00B00000000000B",
        "DLML0NRSN0MEKJ0G0GF0DG000F00D:00000BA00:A4000>@@0C>00000>B?;=?A0<0<0=DCB>B00?I00:7000000B",
        "C0M0000PLKGL0FFCIDJ0HGJLF0FBB9FBE0B0A0CAD@00E0000?0@0A5@<700@:00000@04C000@00JD000200004:",
        "<IN000K0NL000B1BFF0C000E0H0FGEECIA0>0E<0E0GEC0<A70EAC0??000;0?0>C0AIHBD00000BEHA040100070",
        "00KLQR00I0HK000F0KIKGII00000@00D00@@004DGC@BC00DC@D0:0;00<<:00?ADGF0DG00EDE>;000;76000060",
        "0000N0M000;KJ0IICG0D0000LFFEBHB0B>?000EA0=0000D00@0@<00@>40<>@B?0F0?000D0E=H<0D07000000;>",
        "00000OI00JKDD0J0DH0LF0FJ0HF0C0@0D070D00@A0B<EH;GDA?B0CA0800>0EB<>EG<00HE@=:DG@A<79000000;",
        "00000FKLJ0FEKMHBI9ONHH00HAFH0FF=FD@DB00>0<@0000=00?;BDCD@ADB>0A0A0@0<BD00>@A0B0<05500000A",
        "00I4EJ0GN0000ADBKJ0G<JIH@0EI00FD?00<00D00C>AB0GB000;6D@8=>0?@0?E?D@B0;0EDAB@0A?9;900000=0",
        "6A0B00NJI0J00NKL0KI0J00A0J=0KL0>0E0EDE0GI00;A@0EA@<000D?@0;@0DBCC000?AFG00<0?;?=060000060",
        "90000E0KNPLOOIKK000DH0C70CDD00E008C0B@000AFDED0A0?@@?0CA8=90?00070909000C?00A;=?:9230006@",
        "60GCJHLLH000DNJ0KJJ0JHFIHI@E000H?0>BAAFD000CACF0B>900<???800?0>0987?;<0C=0ACB0B:<73577308",
        "0<CDE00NFLOM00JAF00IG0II00B00BE0G04>@000000FCFECA?;>;00A=8<C;=0505<92;:00:00CA600720720:@",
        "7@HD0IM0LPLOPNKLJBHF@G00GGDJJAH0ELAA00D@6;C00E0?1>A?=094;>E0;0907090>>>0000A00;0007800258",
        "00K0FFN:GMONMGKJHIFJHEJIGHIE0F0JF0JKI00FE000B>A0=?0A>A@=0C0??=;;=A:?0?00:>>?A@;>>:006049<",
        ">DHGKMKNNKMNJJ00CJIJEHIB0G20CEG00@000MN0B0DDHBFGEDCA>>00AEB>>>?>:B=9<=@A?0>=09D0089507040",
        "0>GDJKJIFKM00GJIIHG0IF<0FEGFHD@0CA<AMJMM00F0EDE0>0BA00AHHB@BA@;>?=>?A;=09=>8=@:;;788=6889",
        "0@H@LHGKLMFKKILKIFGGKGFJGIH?:EECC?CEFJKKNPL000004A0AFGGD0B>B>9=<08<>0==?0=>>@=?=;:5474060",
        "7:0DFKLJEIF0DDAAAIDHDDA0?00??>BA?ACB000000JONKIEDBEGFB000>B=;?;<>9<<<>=>??;0;0A0014303300",
        "200000<0000000FEAEAB030AB00=>><C;008000=0000KJJGFFFFA00B?A@@>=@?A><====;><;025>0000000000",
        "2@FEJKKKLLIJIHJJGIGIIFFGFFGCCEEBBBDDFHJJKNKLF<0=<?@AFEDC@AAA?>;=0;==<><=<===?=@;996474263",
        "08B>EHDC@8IECDEBC;A0B;<0==?B?=00>=90HEFI0000000:::?=00=CD@6><:3:<;9:=040590007;6834180406"
    };

    public static float[] Shoot()
    {
        var random = new System.Random(7);
        var samples = new float[(int)(Rate * Frame * (Thwip[0].Length - 1))];
        for (int band = 0; band < Thwip.Length; band++)
        {
            string levels = Thwip[band];
            float turn = Mathf.PI * 2f * Lowest * Mathf.Pow(Highest / Lowest, band / (Thwip.Length - 1f)) / Rate;
            float spread = Mathf.Sin(turn) / (2f * Narrow), ring = 2f * Mathf.Cos(turn);
            float in1 = 0f, in2 = 0f, out1 = 0f, out2 = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float noise = (float)random.NextDouble() * 2f - 1f;
                float sound = (spread * (noise - in2) + ring * out1 - (1f - spread) * out2) / (1f + spread);
                in2 = in1;
                in1 = noise;
                out2 = out1;
                out1 = sound;
                float at = i / (Rate * Frame);
                int frame = (int)at;
                samples[i] += sound * Mathf.Lerp(Level(levels[frame]), Level(levels[frame + 1]), at - frame);
            }
        }

        return Even(samples);
    }

    private static float Level(char level) => level == '0' ? 0f : Mathf.Pow(10f, (level - '0' - 40) * 0.075f);

    public static float[] Land() => Make(0.36f, (t, noise) =>
    {
        float smack = Mathf.Min(1f, t / 0.002f) * Mathf.Exp(-55f * t);
        float after = Mathf.Max(0f, t - 0.018f);
        float bubbling = 0.5f - 0.5f * Mathf.Cos(Mathf.PI * 2f * (30f * after + 70f * after * after));
        float squelch = bubbling * Mathf.Min(1f, after / 0.01f) * Mathf.Exp(-10f * after);
        float thump = Mathf.Sin(Mathf.PI * 2f * (70f * t + 1.8f * (1f - Mathf.Exp(-35f * t)))) * Mathf.Min(1f, t / 0.003f) * Mathf.Exp(-28f * t);
        return noise * (0.6f * smack + 1.9f * squelch) + 0.6f * thump + 0.3f * (Drip(t - 0.09f, 420f) + Drip(t - 0.15f, 560f) + Drip(t - 0.23f, 480f));
    }, t => t < 0.05f ? Mathf.Lerp(1900f, 420f, t / 0.05f) : Mathf.Lerp(420f, 1050f, (t - 0.05f) / 0.25f), 0.3f);

    private static float Drip(float t, float pitch) =>
        t < 0f ? 0f : Mathf.Sin(Mathf.PI * 2f * (pitch * t + 9000f * t * t)) * Mathf.Min(1f, t / 0.002f) * Mathf.Exp(-75f * t);

    private static float[] Make(float length, System.Func<float, float, float> shape, System.Func<float, float> pitch, float width)
    {
        var random = new System.Random(7);
        var samples = new float[(int)(Rate * length)];
        float low = 0f, band = 0f;
        for (int i = 0; i < samples.Length; i++)
        {
            float t = i / (float)Rate;
            float step = 2f * Mathf.Sin(Mathf.PI * pitch(t) / Rate);
            low += step * band;
            band += step * ((float)random.NextDouble() * 2f - 1f - low - width * band);
            samples[i] = shape(t, band);
        }

        return Even(samples);
    }

    private static float[] Even(float[] samples)
    {
        float loudest = 0f;
        foreach (float sample in samples) loudest = Mathf.Max(loudest, Mathf.Abs(sample));
        for (int i = 0; i < samples.Length; i++) samples[i] *= 0.85f / loudest * Mathf.Min(1f, (samples.Length - 1 - i) / 400f);
        return samples;
    }
}
