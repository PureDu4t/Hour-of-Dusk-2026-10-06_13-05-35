using UnityEngine;

[RequireComponent(typeof(AudioSource))]
[RequireComponent(typeof(AudioLowPassFilter))]

public class SmartAudioSource : MonoBehaviour
{
    AudioSource _source;
    AudioLowPassFilter _lpf;

    [SerializeField] private Transform _listener;

    [SerializeField] private float _clearVolume = 1.0f;
    [SerializeField] private float _clearCutoff = 20000.0f;
    [SerializeField] private float _occludeVolume = 0.3f;
    [SerializeField] private float _occludeCutoff = 200.0f;

    private bool _isOccluded = false;

    private LayerMask _layerMask;

    void Awake()
    {
        _source = GetComponent<AudioSource>();
        _lpf = GetComponent<AudioLowPassFilter>();
    }

    void Start()
    {
        _layerMask = LayerMask.GetMask("Obstacle");
        _source.Play();
    }

    void Update()
    {
        Vector3 direction = (_listener.position - transform.position).normalized;

        Debug.DrawRay(transform.position, direction * _source.maxDistance, Color.red);

        if (Physics.Raycast(transform.position, direction, out RaycastHit hit, _source.maxDistance))
        {
            if (!hit.collider.CompareTag("Player"))
            {
                if (!_isOccluded)
                {
                    _source.volume = _occludeVolume;
                    _lpf.cutoffFrequency = _occludeCutoff;
                    _isOccluded = true;
                }
            
            }
            else
            {
                if (_isOccluded)
                {
                    _source.volume = _clearVolume;
                    _lpf.cutoffFrequency = _clearCutoff;
                    _isOccluded = false;
                }
            }
        }
    }
}
