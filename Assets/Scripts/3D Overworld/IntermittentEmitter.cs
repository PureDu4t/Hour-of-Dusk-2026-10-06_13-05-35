using UnityEngine;
using UnityEngine.Audio;
using System.Collections;

[RequireComponent(typeof(AudioSource))]
[RequireComponent(typeof(AudioLowPassFilter))]

public class IntermittentEmitter : MonoBehaviour
{
    private AudioSource _source;
    private AudioLowPassFilter _lpf;

    [SerializeField] private AudioResource[] _clips;
    private int _prevIndex = -1;

    //Amplitude
    [SerializeField] private bool _setAmp;
    [SerializeField, Range(0.0f, 1.0f)] private float _minAmp = 0.75f;
    [SerializeField, Range(0.0f, 1.0f)] private float _maxAmp = 1.0f;

    //Pitch
    [SerializeField] private bool _setPitch;
    [SerializeField, Range(-3.0f, 3.0f)] private float _minPitch = 0.8f;
    [SerializeField, Range(-3.0f, 3.0f)] private float _maxPitch = 1.2f;

    //Low Pass Cutoff
    [SerializeField] private bool _setLpfCutoff;
    [SerializeField, Range(20.0f, 20000.0f)] private float _minLpfCutoff = 1200.0f;
    [SerializeField, Range(20.0f, 20000.0f)] private float _maxLpfCutoff = 20000.0f;

    [SerializeField] private float _waitOffset = 2.0f;

    void Awake()
    {
        _source = GetComponent<AudioSource>();
        _lpf = GetComponent<AudioLowPassFilter>();
    }

    void Start()
    {
        _source.playOnAwake = false;
        _source.loop = false;
    }

    void SetPlaybackParameters()
    {
        int index = Random.Range(0, _clips.Length);

        do
        {
            index = Random.Range(0, _clips.Length);
        } while (index == _prevIndex);

        _prevIndex = index;
        _source.resource = _clips[index];

        if (_setAmp)
            _source.volume = Random.Range(_minAmp, _maxAmp);

        if (_setPitch)
            _source.pitch = Random.Range(_minPitch, _maxPitch);

        if (_setLpfCutoff)
            _lpf.cutoffFrequency = Random.Range(_minLpfCutoff, _maxLpfCutoff);
        
        transform.position = GenerateRelativeRandomPosition(transform.position);

        Vector3 direction = Random.onUnitSphere;
        direction.y = Mathf.Abs(direction.y);
        direction *= Random.Range(3.0f, _source.maxDistance);

        StartCoroutine(PlaySound());
    }

    IEnumerator PlaySound()
    {
        _source.Play();

        yield return new WaitForSeconds(
            Random.Range(_source.clip.length, _source.clip.length + _waitOffset)
        );

        SetPlaybackParameters();
    }

    Vector3 GenerateRelativeRandomPosition(Vector3 pos, float minRadius = 3.0f, float maxRadius = 50.0f)
    {
        float radius = Random.Range(minRadius, maxRadius);
        float angleHorizontal = Random.Range(0, Mathf.PI);   
        float angleVertical = Random.Range(0, Mathf.PI); 

        return new Vector3(
            pos.x + radius * Mathf.Cos(angleHorizontal),
            pos.y + radius * Mathf.Sin(angleVertical),
            pos.z + radius * Mathf.Cos(angleHorizontal)
        );
    }
}
