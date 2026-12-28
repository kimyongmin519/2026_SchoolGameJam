using UnityEngine;
using UnityEngine.Events;
using System;

public class VoiceWeapon : MonoBehaviour {
    [Serializable] class Model { public int window; public string[] labels; public float[] weights,bias; }
    [Serializable] public class Trigger : UnityEvent<string> {}
    public TextAsset modelJson;
    [Range(0,1)] public float threshold=.7f;
    public Trigger onStartSound=new Trigger(), onEndSound=new Trigger();
    public string current;
    public float score;
    [Header("Sword tuning")]
    public string swordLabel="검";
    [Range(.1f,1f)] public float swordThreshold=.5f;
    [Range(.5f,1.5f)] public float swordVsBackground=1f;
    [Header("Live diagnostics")]
    public string rawTop;
    [Range(0,1)] public float backgroundScore, swordScore, swordPeak;
    public float backgroundAtPeak;
    public string topAtPeak;
    float expires;
    int swordIndex;
    int Decide(int winner){
        double sum=0;
        foreach(double z in logits) sum+=Math.Exp(z-logits[winner]);
        score=(float)(1/sum);
        rawTop=m.labels[winner];
        backgroundScore=(float)(Math.Exp(logits[0]-logits[winner])/sum);
        if(swordIndex>0){
            swordScore=(float)(Math.Exp(logits[swordIndex]-logits[winner])/sum);
            if(Time.unscaledTime>=expires || swordScore>swordPeak){
                swordPeak=swordScore; backgroundAtPeak=backgroundScore; topAtPeak=rawTop;
                expires=Time.unscaledTime+1.5f;
            }
            if(winner==swordIndex || winner==0){
                if(swordScore<swordThreshold || swordScore<=backgroundScore*swordVsBackground)return 0;
                for(int k=1;k<logits.Length;k++)if(logits[k]>logits[swordIndex])return 0;
                return swordIndex;
            }
        }
        return score>=threshold ? winner : 0;
    }
    Model m;
    AudioClip mic;
    float[] samples,mono;
    double[] re=new double[512], im=new double[512], feat=new double[33], logits;
     int active,quiet,last,filled;
    void OnEnable(){
        if(!modelJson || Microphone.devices.Length==0){Debug.LogError("Assign model JSON and check microphone.");enabled=false;return;}
        m=JsonUtility.FromJson<Model>(modelJson.text);
        swordIndex=Array.IndexOf(m.labels,swordLabel);
        if(swordIndex<=0)Debug.LogWarning("Set Sword Label to the exact class name: "+string.Join(", ",m.labels));
        expires=0; swordScore=swordPeak=0; current=m.labels[0];
        int size=m.window;
        if(size!=1024 && size!=2048 && size!=4096 && size!=8192)size=1024;
        mono=new float[size];
        logits=new double[m.labels.Length];
        mic=Microphone.Start(null,true,3,16000);
        if(!mic){Debug.LogError("Microphone unavailable");enabled=false;return;}
        samples=new float[Mathf.CeilToInt((float)mono.Length*mic.frequency/16000)*mic.channels];
        last=filled=active=quiet=0;
    }
    void OnDisable(){
        if(mic){Microphone.End(null);Destroy(mic);mic=null;}
        if(active!=0)onEndSound.Invoke(m.labels[active]);
        active=0;current="";
    }
    void Update(){
        if(!mic)return;

        int pos=Microphone.GetPosition(null),n=samples.Length/mic.channels;
        if(pos<0 || pos==last)return;
        filled=Math.Min(n,filled+(pos-last+mic.samples)%mic.samples);last=pos;
        if(filled<n || !mic.GetData(samples,(pos-n+mic.samples)%mic.samples))return;
        for(int i=0;i<mono.Length;i++){
            double p=i*mic.frequency/16000.0;int j=(int)p;
            float a=0,b=0;
            for(int c=0;c<mic.channels;c++){
                a+=samples[j*mic.channels+c];b+=samples[Math.Min(j+1,n-1)*mic.channels+c];
            }
            mono[i]=Mathf.Lerp(a,b,(float)(p-j))/mic.channels;
        }
        Extract();
        int best=0;
        for(int k=0;k<logits.Length;k++){
            double z=m.bias[k];
            for(int j=0;j<33;j++)z+=feat[j]*m.weights[j*logits.Length+k];
            logits[k]=z;if(z>logits[best])best=k;
        }
        best=Decide(best);
        if(best==0 && ++quiet<2)return;
        if(best!=0)quiet=0;
        if(active==best)return;
        int old=active;active=best;current=m.labels[best];
        if(old!=0)onEndSound.Invoke(m.labels[old]);
        if(best!=0){Debug.Log("VoiceForge: "+current);onStartSound.Invoke(current);}
    }
    public void ReadHudLevels(float[] output){
        if(mono==null || output.Length==0)return;
        int start=0;
        for(int i=0;i<output.Length;i++){
            int end=(i+1)*mono.Length/output.Length;
            float energy=0;
            for(int j=start;j<end;j++)energy+=mono[j]*mono[j];
            output[i]=Mathf.Clamp01(Mathf.Sqrt(energy/Mathf.Max(1,end-start))*12);
            start=end;
        }
    }
    void Extract(){
        Array.Clear(feat,0,33);double energy=0;
        for(int t=0;t<mono.Length/512;t++){
            for(int i=0;i<512;i++){
                double v=mono[t*512+i];energy+=v*v;
                re[i]=v*(.5-.5*Math.Cos(2*Math.PI*i/511));im[i]=0;
            }
            for(int i=1,j=0;i<512;i++){
                int bit=256;while((j&bit)!=0){j^=bit;bit>>=1;}j^=bit;
                if(i<j){double tmp=re[i];re[i]=re[j];re[j]=tmp;}
            }
            for(int l=2;l<=512;l*=2)
                for(int j=0;j<l/2;j++){
                    double c=Math.Cos(-2*Math.PI*j/l),s=Math.Sin(-2*Math.PI*j/l);
                    for(int a=j;a<512;a+=l){
                        int b=a+l/2;double u=c*re[b]-s*im[b],v=c*im[b]+s*re[b];
                        re[b]=re[a]-u;im[b]=im[a]-v;re[a]+=u;im[a]+=v;
                    }
                }
            for(int j=0;j<16;j++){
                double e=0;
                for(int k=1+j*16;k<=16+j*16;k++)e+=re[k]*re[k]+im[k]*im[k];
                double v=Math.Log(1e-5+Math.Sqrt(e/16)/512);
                feat[j]+=v/(mono.Length/512);feat[j+16]+=v*v/(mono.Length/512);
            }
        }
        for(int j=0;j<16;j++)feat[16+j]=Math.Sqrt(Math.Max(0,feat[16+j]-feat[j]*feat[j]));
        feat[32]=Math.Log(1e-5+Math.Sqrt(energy/mono.Length));
    }
}

