using UnityEngine;

public static class ExpeditionAudio
{
    const int Rate=22050;
    static AudioClip Tone(string name,float[] notes,float length)
    {
        int n=Mathf.CeilToInt(Rate*length);
        var samples=new float[n];
        float segment=length/notes.Length;
        for(int i=0;i<n;i++) {
            float t=(float)i/Rate;
            int k=Mathf.Min(notes.Length-1,(int)(t/segment));
            float local=t-k*segment;
            float envelope=Mathf.Min(1,local*90)*Mathf.Exp(-local*10)*Mathf.Min(1,(segment-local)*45);
            float phase=2*Mathf.PI*notes[k]*local;
            samples[i]=envelope*(Mathf.Sin(phase)*.30f+Mathf.Sin(phase*2)*.08f);
        }
        var clip=AudioClip.Create(name,n,1,Rate,false);clip.SetData(samples,0);return clip;
    }
    public static AudioClip[] CreateCues() => new[] {
        Tone("Field click",new[]{520f},.13f),
        Tone("Gather",new[]{390f,590f},.27f),
        Tone("Build",new[]{330f,440f,660f},.48f)
    };
    public static AudioClip CreateCoast()
    {
        int n=Rate*8;var data=new float[n];var rng=new System.Random(42);
        float low=0;
        for(int i=0;i<n;i++) {
            float noise=(float)rng.NextDouble()*2-1;
            low=low*.97f+noise*.03f;
            float wave=.5f+.25f*Mathf.Sin(2*Mathf.PI*i/n*3)+.20f*Mathf.Sin(2*Mathf.PI*i/n*5);
            float edge=Mathf.Min(1,Mathf.Min(i,n-1-i)/500f);
            data[i]=low*wave*edge*2;
        }
        var clip=AudioClip.Create("Coastal wind",n,1,Rate,false);clip.SetData(data,0);return clip;
    }
}

