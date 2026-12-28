using UnityEngine;
using UnityEngine.Events;
using System;

public class VoiceWeapon : MonoBehaviour {
    [Serializable] class Model {
        public int version,rate,hop,pre,steps,step,frame,fft,bands,restHops;
        public float start,rest,sharpness;
        public string[] labels;
        public float[] filters,weights,bias;
    }
    [Serializable] public class Trigger : UnityEvent<string> {}
    const int Block=64;
    public TextAsset modelJson;
    [Range(0,1)] public float minConfidence;
    public string[] ignoredLabels={"기타"};
    public Trigger onStartSound=new Trigger(), onEndSound=new Trigger();
    [Header("Live diagnostics")]
    public string current;
    public string rawTop;
    [Range(0,1)] public float score;
    Model m;
    AudioClip mic;
    float[] block,ring;
    double[] re,im,feat,logits,window;
    int active,last,quiet,need;
    long total,pending;
    double phase,level1,level2,hopEnergy;
    float previous;
    void OnEnable(){
        if(!modelJson || Microphone.devices.Length==0){Debug.LogError("Assign model JSON and check microphone.");enabled=false;return;}
        m=JsonUtility.FromJson<Model>(modelJson.text);
        if(m==null || m.version!=4 || m.filters==null || m.weights==null || m.labels==null || m.weights.Length!=m.steps*m.bands*m.labels.Length){
            Debug.LogError("Export the model JSON again with VoiceForge4.",this);enabled=false;return;
        }
        need=(m.steps-1)*m.step+m.frame;
        ring=new float[m.rate];
        re=new double[m.fft];im=new double[m.fft];
        feat=new double[m.steps*m.bands];
        logits=new double[m.labels.Length];
        window=new double[m.frame];
        for(int i=0;i<m.frame;i++)window[i]=.5-.5*Math.Cos(2*Math.PI*i/(m.frame-1));
        Microphone.GetDeviceCaps(null,out int low,out int high);
        int frequency=high>0 ? Mathf.Clamp(44100,low,high) : 44100;
        mic=Microphone.Start(null,true,3,frequency);
        if(!mic){Debug.LogError("Microphone unavailable");enabled=false;return;}
        block=new float[Block*mic.channels];
        active=last=0;total=0;pending=-m.pre-1;quiet=m.restHops;
        phase=level1=level2=hopEnergy=0;previous=0;
        current=m.labels[0];rawTop="";score=0;
    }
    void OnDisable(){
        if(mic){Microphone.End(null);Destroy(mic);mic=null;}
        End();
        current="";
    }
    void Update(){
        if(!mic)return;
        int pos=Microphone.GetPosition(null);
        if(pos<0)return;
        while(mic && (pos-last+mic.samples)%mic.samples>=Block){
            if(!mic.GetData(block,last))return;
            last=(last+Block)%mic.samples;
            Resample();
        }
    }
    void Resample(){
        double stride=(double)mic.frequency/m.rate;
        int channels=mic.channels;
        for(int i=0;i<Block;i++){
            float value=0;
            for(int c=0;c<channels;c++)value+=block[i*channels+c];
            value/=channels;
            while(phase<=1){
                Push((float)(previous+(value-previous)*phase));
                if(!mic)return;
                phase+=stride;
            }
            phase-=1;
            previous=value;
        }
    }
    void Push(float value){
        ring[total++%ring.Length]=value;
        hopEnergy+=(double)value*value;
        if(total%m.hop==0)Listen();
    }
    void Listen(){
        double level=Math.Sqrt(hopEnergy/m.hop),smooth=(level+level1+level2)/3;
        level2=level1;level1=level;hopEnergy=0;
        if(smooth<m.rest){
            if(++quiet==m.restHops)End();
        }
        else if(quiet<m.restHops)quiet=0;
        else if(smooth>=m.start){
            quiet=0;
            pending=total-m.hop-m.pre;
        }
        if(pending>=-m.pre && total>=pending+need){
            long from=pending;
            pending=-m.pre-1;
            Fire(from);
        }
    }
    void Fire(long from){
        Extract(from);
        int best=0,count=logits.Length;
        for(int k=0;k<count;k++){
            double z=m.bias[k];
            for(int j=0;j<feat.Length;j++)z+=feat[j]*m.weights[j*count+k];
            logits[k]=z*m.sharpness;
            if(logits[k]>logits[best])best=k;
        }
        double sum=0;
        for(int k=0;k<count;k++)sum+=Math.Exp(logits[k]-logits[best]);
        score=(float)(1/sum);
        rawTop=m.labels[best];
        if(best==0 || score<minConfidence || Array.IndexOf(ignoredLabels,rawTop)>=0)return;
        End();
        active=best;
        current=rawTop;
        Debug.Log("VoiceForge: "+current);
        onStartSound.Invoke(current);
    }
    void End(){
        if(active==0)return;
        string label=m.labels[active];
        active=0;
        current=m.labels[0];
        onEndSound.Invoke(label);
    }
    public void ReadHudLevels(float[] output){
        if(ring==null || output.Length==0)return;
        const int span=1024;
        int start=0;
        for(int i=0;i<output.Length;i++){
            int end=(i+1)*span/output.Length;
            float energy=0;
            for(int j=start;j<end;j++){
                float value=Sample(total-span+j);
                energy+=value*value;
            }
            output[i]=Mathf.Clamp01(Mathf.Sqrt(energy/Mathf.Max(1,end-start))*12);
            start=end;
        }
    }
    float Sample(long index){return index<0 ? 0 : ring[index%ring.Length];}
    void Extract(long from){
        int size=m.fft,bins=size/2+1;
        double mean=0;
        for(int t=0;t<m.steps;t++){
            for(int i=0;i<size;i++){
                re[i]=i<m.frame ? Sample(from+t*m.step+i)*window[i] : 0;
                im[i]=0;
            }
            Transform(size);
            for(int k=0;k<bins;k++)re[k]=Math.Sqrt(re[k]*re[k]+im[k]*im[k]);
            for(int b=0;b<m.bands;b++){
                double value=0;
                for(int k=0;k<bins;k++)value+=re[k]*m.filters[b*bins+k];
                value=Math.Log(1e-4+value);
                feat[t*m.bands+b]=value;
                mean+=value;
            }
        }
        mean/=feat.Length;
        for(int j=0;j<feat.Length;j++)feat[j]-=mean;
    }
    void Transform(int size){
        for(int i=1,j=0;i<size;i++){
            int bit=size>>1;
            while((j&bit)!=0){j^=bit;bit>>=1;}
            j^=bit;
            if(i<j)(re[i],re[j])=(re[j],re[i]);
        }
        for(int l=2;l<=size;l*=2)
            for(int j=0;j<l/2;j++){
                double c=Math.Cos(-2*Math.PI*j/l),s=Math.Sin(-2*Math.PI*j/l);
                for(int a=j;a<size;a+=l){
                    int b=a+l/2;
                    double u=c*re[b]-s*im[b],v=c*im[b]+s*re[b];
                    re[b]=re[a]-u;im[b]=im[a]-v;re[a]+=u;im[a]+=v;
                }
            }
    }
}
