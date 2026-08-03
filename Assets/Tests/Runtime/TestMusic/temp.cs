using System.Collections;
using System.Collections.Generic;
using MagicTavern.FrontEngine.Metronome;
using UnityEngine;

public class temp : MonoBehaviour
{
    public AudioClip clip;
    // Start is called before the first frame update
    void Start()
    {
        int bpm = UniBpmAnalyzer.AnalyzeBpm(clip);
        Debug.Log("clip bpm: " + bpm);
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}