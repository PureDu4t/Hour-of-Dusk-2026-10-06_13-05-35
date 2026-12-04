using UnityEngine;
using UnityEngine.Audio;

public class SnapshotController : MonoBehaviour
{
    [SerializeField] private AudioMixerSnapshot _emotionalSnapshot;
    [SerializeField] private AudioMixerSnapshot _actionSnapshot;

    [SerializeField] private float _transitionTime = 1.0f;

    private bool _isEmotional;

    [Header("Weighted Snapshots")]
    [SerializeField] private AudioMixer _mixer;
    [SerializeField] private AudioMixerSnapshot[] _snapshots;
    [SerializeField] private float[] _weights;

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.T))
        {
            if (_isEmotional)
            {
                _actionSnapshot.TransitionTo(_transitionTime);
                _isEmotional = false;
            }
            else
            {
                _emotionalSnapshot.TransitionTo(_transitionTime);
                _isEmotional = true;
            }
        }

        if (Input.GetKeyDown(KeyCode.Y))
        {
            _mixer.TransitionToSnapshots(_snapshots, _weights, _transitionTime);
        }
    }
}