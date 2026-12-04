using System.Collections;
using UnityEngine;
using UnityEngine.Audio;

public class ExposedParamController : MonoBehaviour
{
    [SerializeField] private AudioMixer _mixer;
    [SerializeField] private float _transitionDuration;
    
    [SerializeField] private float _pitch1 = 0.5f;
    [SerializeField] private float _pitch2 = 2.0f;
    
    private bool _inCoroutine;
    
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.R) && !_inCoroutine)
        {
            StartCoroutine(ParamTransition());
        }
    }

    IEnumerator ParamTransition()
    {
        _inCoroutine = true;
        
        // Define source and destination values
        _mixer.GetFloat("Pitch", out float source);
        float destination = Mathf.Approximately(source, _pitch1) ? _pitch2 : _pitch1;
        
        // Transition
        float elapsedTime = 0.0f;

        while (elapsedTime < _transitionDuration)
        {
            float value = Mathf.Lerp(source, destination, elapsedTime / _transitionDuration);
            _mixer.SetFloat("Pitch", value);

            elapsedTime += Time.deltaTime;
            
            yield return null;
        }
        
        _mixer.SetFloat("Pitch", destination);
        
        _inCoroutine = false;
    }
}