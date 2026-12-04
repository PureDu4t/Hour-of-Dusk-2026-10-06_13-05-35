using UnityEngine;
using TMPro;
using System.Collections.Generic;

[RequireComponent(typeof(ChuckSubInstance), typeof(ChuckFloatArraySyncer))]
public class ChuckTestScript : MonoBehaviour
{
    [SerializeField] private TMP_Text _analysisText;
    [Header("Audio Measurement")]
    [UnityEngine.Serialization.FormerlySerializedAs("_levelWindowSeconds")]
    [SerializeField, Min(0.01f)] private float _rmsWindowSeconds = 0.2f;
    [SerializeField] private Vector2 _rmsDbRange = new Vector2(-60f, -20f);
    private float _rmsLevel;
    [Header("Response Delay (seconds): X = Minimum, Y = Maximum")]
    [SerializeField] private Vector2 _responseDelayRange = new Vector2(0f, 0.6f);
    private float[] _responseDelays;
    private float[] _delayedRms;
    private float _longestDelay;
    private struct AudioFrame
    {
        public float Time;
        public Vector4 Levels; // bass, mid, high, RMS
    }
    private readonly List<AudioFrame> _audioHistory = new List<AudioFrame>();
    [Header("Band Levels: X = Floor dB, Y = Full Opacity dB")]
    [SerializeField] private Vector2 _bassDbRange = new Vector2(-60f, -20f);
    [SerializeField] private Vector2 _midDbRange = new Vector2(-60f, -20f);
    [SerializeField] private Vector2 _highDbRange = new Vector2(-60f, -20f);
    [SerializeField] private bool _previewFullOpacity;
    [SerializeField, Range(0f, 1f)] private float _opacityFloor = 0.1f;
    [SerializeField] private SpriteRenderer _inkPatch;
    [SerializeField] private Color[] _pitchColors = new Color[12];
    [Header("Dot Wall")]
    [SerializeField, Min(1)] private int _totalDots = 100;
    [SerializeField] private Vector2 _horizontalRange = new Vector2(-5f, 5f);
    [SerializeField] private Vector2 _verticalRange = new Vector2(-5f, 5f);
    [SerializeField, Min(0f)] private float _minimumGap = 1f;
    [SerializeField, Range(0f, 2f)] private float _gapVariation = 0.2f;
    [SerializeField, Min(0.01f)] private float _dotSize = 0.35f;
    [SerializeField] private Vector2 _sizeVariationRange = new Vector2(0.8f, 1.2f);
    [SerializeField] private float _backgroundDistance = 20f;
    private SpriteRenderer[] _patches = new SpriteRenderer[0];
    private float[] _sizeMultipliers = new float[0];
    private float[] _dotSpacing = new float[0];
    private Vector3[] _patchOffsets = new Vector3[0];
    private float[] _patchRotations = new float[0];
    private int[] _patchPitchClasses = new int[0];
    private int[] _patchBands;
    [Header("Gentle Motion")]
    [SerializeField, Min(0f)] private float _minMotion = 0.03f;
    [SerializeField, Min(0f)] private float _maxMotion = 0.4f;
    private float[] _motionAmounts = new float[0];
    [SerializeField, Min(0f)] private float _motionSpeed = 0.5f;
    private Vector2[] _motionPhases = new Vector2[0];
    private float _motionTime;
    private float[] _safeMotion;
    private Vector2 _wallHorizontalRange;
    private Vector2 _wallVerticalRange;
    private ChuckFloatArraySyncer _syncer;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        _patches = new SpriteRenderer[_totalDots];
        _sizeMultipliers = new float[_totalDots];
        _dotSpacing = new float[_totalDots];
        _patchOffsets = new Vector3[_totalDots];
        _patchRotations = new float[_totalDots];
        _patchPitchClasses = new int[_totalDots];
        _patchBands = new int[_totalDots];
        _responseDelays = new float[_totalDots];
        _delayedRms = new float[_totalDots];
        _motionAmounts = new float[_totalDots];
        _motionPhases = new Vector2[_totalDots];
        _wallHorizontalRange = _horizontalRange;
        _wallVerticalRange = _verticalRange;
        GeneratePositions();
        _safeMotion = new float[_totalDots];
        for (int i = 0; i < _totalDots; i++)
        {
            _safeMotion[i] = float.PositiveInfinity;
            for (int j = 0; j < _totalDots; j++)
            {
                if (i == j) continue;
                float spare = Vector3.Distance(_patchOffsets[i], _patchOffsets[j]) - _minimumGap;
                _safeMotion[i] = Mathf.Min(_safeMotion[i], Mathf.Max(0f, spare * 0.45f));
            }
        }
        _syncer = GetComponent<ChuckFloatArraySyncer>();
        GetComponent<ChuckSubInstance>().RunFile("BGMAnalysis.ck",
            _rmsWindowSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture));
        _syncer.SyncFloatArray(GetComponent<ChuckSubInstance>(), "paintData");

        for (int i = 0; i < _patches.Length; i++)
        {
            _motionPhases[i] = new Vector2(Random.Range(0f, Mathf.PI * 2f), Random.Range(0f, Mathf.PI * 2f));
            _patches[i] = Instantiate(_inkPatch, transform);
            _sizeMultipliers[i] = Random.Range(_sizeVariationRange.x, _sizeVariationRange.y);
            _patchPitchClasses[i] = Random.Range(0, 12);
            _patchBands[i] = Random.Range(0, 3);
            _responseDelays[i] = Random.Range(_responseDelayRange.x, _responseDelayRange.y);
            _longestDelay = Mathf.Max(_longestDelay, _responseDelays[i]);
            Color initialColor = _pitchColors[_patchPitchClasses[i]];
            initialColor.a = 0f;
            _patches[i].color = initialColor;

            _patchRotations[i] = Random.Range(0f, 360f);
            _patches[i].transform.localPosition = _patchOffsets[i];
            _patches[i].transform.localRotation = Quaternion.Euler(0f, 0f, _patchRotations[i]);
            _patches[i].transform.localScale = Vector3.one * _dotSize * _sizeMultipliers[i];
        }
    }

    // Update is called once per frame
    void Update()
    {
        double[] paintData = _syncer.GetCurrentArray();
        // ChucK supplies this array asynchronously after playback starts.
        if (paintData == null || paintData.Length < 16)
            return;

        // Power-to-decibel conversion relative to an FFT energy of 1.
        // The tiny lower bound keeps silence from taking log(0).
        float rmsDb = 20f * Mathf.Log10(Mathf.Max((float)paintData[15], 1e-12f));
        _rmsLevel = Mathf.InverseLerp(_rmsDbRange.x, _rmsDbRange.y, rmsDb);

        float bassDb = 10f * Mathf.Log10(Mathf.Max((float)paintData[0], 1e-12f));
        float midDb = 10f * Mathf.Log10(Mathf.Max((float)paintData[1], 1e-12f));
        float highDb = 10f * Mathf.Log10(Mathf.Max((float)paintData[2], 1e-12f));

        float bass = Mathf.InverseLerp(_bassDbRange.x, _bassDbRange.y, bassDb);
        float mid = Mathf.InverseLerp(_midDbRange.x, _midDbRange.y, midDb);
        float high = Mathf.InverseLerp(_highDbRange.x, _highDbRange.y, highDb);

        float now = Time.time;
        if (_audioHistory.Count == 0)
            _audioHistory.Add(new AudioFrame { Time = now - _longestDelay - 0.01f, Levels = Vector4.zero });
        _audioHistory.Add(new AudioFrame { Time = now, Levels = new Vector4(bass, mid, high, _rmsLevel) });
        // Keep one sample preceding the oldest requested time for interpolation.
        int discard = 0;
        while (discard + 1 < _audioHistory.Count && _audioHistory[discard + 1].Time < now - _longestDelay)
            discard++;
        if (discard > 0)
            _audioHistory.RemoveRange(0, discard);

        if (_analysisText != null)
            _analysisText.text =
                "Bass: " + bassDb.ToString("F1") + " dB" +
                "\nMid: " + midDb.ToString("F1") + " dB" +
                "\nHigh: " + highDb.ToString("F1") + " dB" +
                "\nRMS: " + rmsDb.ToString("F1") + " dB";

        for (int i = 0; i < _patches.Length; i++)
        {
            int pitchClass = _patchPitchClasses[i];
            Color patchColor = _pitchColors[pitchClass];
            Vector4 delayed = ReadAudioAt(now - _responseDelays[i]);
            float bandOpacity = delayed[_patchBands[i]];
            _delayedRms[i] = delayed.w;

            float targetAlpha = _previewFullOpacity ? 1f : Mathf.Lerp(_opacityFloor, 1f, bandOpacity);
            patchColor.a = Mathf.MoveTowards(_patches[i].color.a, targetAlpha, Time.deltaTime);
            _patches[i].color = patchColor;

        }
    }


    // Sample the shared audio history without allocating a separate buffer per dot.
    Vector4 ReadAudioAt(float time)
    {
        int low = 0;
        int high = _audioHistory.Count - 1;
        while (high - low > 1)
        {
            int middle = (low + high) / 2;
            if (_audioHistory[middle].Time <= time)
                low = middle;
            else
                high = middle;
        }
        AudioFrame before = _audioHistory[low];
        AudioFrame after = _audioHistory[high];
        float blend = Mathf.InverseLerp(before.Time, after.Time, time);
        return Vector4.Lerp(before.Levels, after.Levels, blend);
    }

    // Random scatter within a rectangle; enlarge both dimensions if it cannot fit.
    void GeneratePositions()
    {
        for (int i = 0; i < _totalDots; i++)
            _dotSpacing[i] = _minimumGap * (1f + Random.Range(0f, _gapVariation));

        for (int layoutAttempt = 0; layoutAttempt < 30; layoutAttempt++)
        {
            bool complete = true;
            for (int i = 0; i < _totalDots; i++)
            {
                bool placed = false;
                for (int attempt = 0; attempt < 500; attempt++)
                {
                    Vector3 candidate = new Vector3(
                        Random.Range(_wallHorizontalRange.x, _wallHorizontalRange.y),
                        Random.Range(_wallVerticalRange.x, _wallVerticalRange.y),
                        _backgroundDistance);
                    placed = true;
                    for (int j = 0; j < i; j++)
                    {
                        if (Vector3.Distance(candidate, _patchOffsets[j]) < Mathf.Max(_dotSpacing[i], _dotSpacing[j]))
                        {
                            placed = false;
                            break;
                        }
                    }
                    if (placed)
                    {
                        _patchOffsets[i] = candidate;
                        break;
                    }
                }
                if (!placed)
                {
                    complete = false;
                    break;
                }
            }
            if (complete)
            {
                Debug.Log("Dot wall: " + _totalDots + " dots; X " + _wallHorizontalRange + "; Y " + _wallVerticalRange);
                return;
            }

            float centerX = (_wallHorizontalRange.x + _wallHorizontalRange.y) * 0.5f;
            float centerY = (_wallVerticalRange.x + _wallVerticalRange.y) * 0.5f;
            float halfWidth = Mathf.Max(0.5f, (_wallHorizontalRange.y - _wallHorizontalRange.x) * 0.625f);
            float halfHeight = Mathf.Max(0.5f, (_wallVerticalRange.y - _wallVerticalRange.x) * 0.625f);
            _wallHorizontalRange = new Vector2(centerX - halfWidth, centerX + halfWidth);
            _wallVerticalRange = new Vector2(centerY - halfHeight, centerY + halfHeight);
        }
        throw new System.InvalidOperationException("Could not place dot wall. Increase its position ranges or reduce spacing.");
    }

    void LateUpdate()
    {
        _motionTime += Time.deltaTime * _motionSpeed;
        for (int i = 0; i < _patches.Length; i++)
        {
            // Keep each dot inside a safe circle around its original position.
            // Both neighbors may move, so reserve less than half the available gap.
            float targetMotion = Mathf.Lerp(_minMotion, _maxMotion, _delayedRms[i]);
            _motionAmounts[i] = Mathf.MoveTowards(_motionAmounts[i], targetMotion, Time.deltaTime);
            float radius = Mathf.Min(_motionAmounts[i], _safeMotion[i]);

            Vector3 position = _patchOffsets[i];
            position.x += Mathf.Sin(_motionTime + _motionPhases[i].x) * radius * 0.7071f;
            position.y += Mathf.Sin(_motionTime * 0.8f + _motionPhases[i].y) * radius * 0.7071f;
            position.x = Mathf.Clamp(position.x, _wallHorizontalRange.x, _wallHorizontalRange.y);
            position.y = Mathf.Clamp(position.y, _wallVerticalRange.x, _wallVerticalRange.y);
            _patches[i].transform.localPosition = position;
        }
    }

}
