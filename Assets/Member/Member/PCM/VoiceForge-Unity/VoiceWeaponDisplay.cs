using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(VoiceWeapon))]
[DisallowMultipleComponent]
public class VoiceWeaponDisplay : MonoBehaviour
{
    [System.Serializable]
    public class Binding
    {
        public string soundName;
        public GameObject weaponObject;
        public UnityEvent onStart = new UnityEvent();
        public UnityEvent onStop = new UnityEvent();
    }

    public Binding[] bindings = new Binding[0];
    VoiceWeapon source;
    Binding selected;

    void Awake()
    {
        source = GetComponent<VoiceWeapon>();
        foreach (var b in bindings)
        {
            if (b == null || !b.weaponObject) continue;
            if (transform.IsChildOf(b.weaponObject.transform) || !b.weaponObject.scene.IsValid())
            {
                Debug.LogWarning("Choose a separate weapon object from the Hierarchy.", this);
                b.weaponObject = null;
                continue;
            }
            b.weaponObject.SetActive(false);
        }
    }

    void OnEnable()
    {
        source.onStartSound.AddListener(Show);
        source.onEndSound.AddListener(Hide);
    }

    void OnDisable()
    {
        source.onStartSound.RemoveListener(Show);
        source.onEndSound.RemoveListener(Hide);
        Clear();
    }

    void Show(string label)
    {
        Clear();
        foreach (var b in bindings)
        {
            if (b == null || b.soundName != label) continue;
            selected = b;
            if (b.weaponObject) b.weaponObject.SetActive(true);
            b.onStart?.Invoke();
            return;
        }
        Debug.LogWarning("Missing weapon binding: " + label, this);
    }

    void Hide(string label)
    {
        if (selected != null && selected.soundName == label) Clear();
    }

    void Clear()
    {
        var b = selected;
        selected = null;
        if (b == null) return;
        if (b.weaponObject) b.weaponObject.SetActive(false);
        b.onStop?.Invoke();
    }
}
