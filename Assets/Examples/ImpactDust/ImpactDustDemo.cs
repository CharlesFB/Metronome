using System.Collections;
using UnityEngine;

namespace FB.Metronome.Examples.ImpactDust
{
    public sealed class ImpactDustDemo : MonoBehaviour
    {
        public Rigidbody[] bodies;
        public bool loop=true;
        [Min(3)] public float cycleSeconds=7;
        private Vector3[] positions;
        private Quaternion[] rotations;
        private Coroutine sequence;
        private void Awake()
        {
            positions=new Vector3[bodies.Length];rotations=new Quaternion[bodies.Length];
            for(int i=0;i<bodies.Length;i++){positions[i]=bodies[i].position;rotations[i]=bodies[i].rotation;}
        }
        private void OnEnable(){Replay();}
        public void Replay()
        {
            if(sequence!=null)StopCoroutine(sequence);
            sequence=StartCoroutine(DropSequence());
        }
        private IEnumerator DropSequence()
        {
            do
            {
                for(int i=0;i<bodies.Length;i++)
                {
                    var body=bodies[i];body.isKinematic=false;body.velocity=Vector3.zero;body.angularVelocity=Vector3.zero;
                    body.isKinematic=true;body.position=positions[i];body.rotation=rotations[i];
                    body.GetComponent<ImpactDustEmitter>().ResetEffect();
                }
                yield return new WaitForSeconds(.6f);
                foreach(var body in bodies)
                {body.isKinematic=false;body.WakeUp();yield return new WaitForSeconds(.7f);}
                yield return new WaitForSeconds(Mathf.Max(3,cycleSeconds-.6f-bodies.Length*.7f));
            }while(loop);
            sequence=null;
        }
        private void OnDisable()
        {
            if(sequence!=null)StopCoroutine(sequence);sequence=null;
            if(bodies==null)return;
            foreach(var body in bodies)if(body){body.isKinematic=true;body.GetComponent<ImpactDustEmitter>().ResetEffect();}
        }
        private void Update(){if(Input.GetKeyDown(KeyCode.R))Replay();}
        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(24,24,370,110),GUI.skin.box);
            GUILayout.Label("IMPACT / SEAM DUST");
            GUILayout.Label("Three physical drops · outward contact dust");
            loop=GUILayout.Toggle(loop,"Loop demonstration");
            if(GUILayout.Button("Replay  [ R ]"))Replay();
            GUILayout.EndArea();
        }
    }
}
