using FB.Metronome.Analysis;
using UnityEngine.Scripting.APIUpdating;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace FB.Metronome.Tests.Runtime
{
    [MovedFrom(true, sourceNamespace: "", sourceAssembly: "Assembly-CSharp", sourceClassName: "temp")]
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
}
