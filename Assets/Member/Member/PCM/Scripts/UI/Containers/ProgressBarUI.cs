using UnityEngine;
using UnityEngine.UI;

namespace PCM.UI.Containers
{
    [ExecuteAlways]
    public class ProgressBarUI : MonoBehaviour
    {
        public RectTransform mask, content;
        public Text normal, inverted;
        [Range(0,1)] public float progress;
        void OnEnable()=>SetProgress(progress);
        void OnRectTransformDimensionsChange()
        {
            if(mask && content) SetProgress(progress);
        }
        public void SetProgress(float value)
        {
            progress=Mathf.Clamp01(value);
            if(!mask || !content)return;
            mask.anchorMax=new Vector2(progress,1);
            content.sizeDelta=new Vector2(((RectTransform)transform).rect.width,0);
        }
        public void SetValue(int amount,int max)
        {
            SetProgress(max>0?(float)amount/max:0);
            if(normal && inverted)normal.text=inverted.text=amount+"/"+max;
        }
    }
}
