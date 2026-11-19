using UnityEngine;

namespace FB.Metronome.Examples.ImpactDust
{
    /// <summary>在朝上的碰撞面处，沿方块接触边缘向外发射灰尘。粒子使用世界坐标。</summary>
    [RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
    public sealed class ImpactDustEmitter : MonoBehaviour
    {
        public ParticleSystem dust;
        public ParticleSystem debris;
        [Min(0)] public float minimumImpactSpeed = 1;
        [Min(0)] public float cooldown = .65f;
        [Range(12, 240)] public int dustCount = 100;
        private float nextImpact;
        public int ImpactCount { get; private set; }

        private void OnCollisionEnter(Collision collision)
        {
            for(int i=0;i<collision.contactCount;i++)
            {
                var contact=collision.GetContact(i);
                if(TryEmitImpact(contact.point,contact.normal,collision.relativeVelocity.magnitude))break;
            }
        }
        public bool TryEmitImpact(Vector3 point,Vector3 normal,float speed)
        {
            if(Time.time < nextImpact || speed < minimumImpactSpeed || Vector3.Dot(normal,Vector3.up)<.7f)return false;
            Burst(point.y,speed);nextImpact=Time.time+cooldown;ImpactCount++;return true;
        }

        public void Burst(float surfaceY, float impactSpeed)
        {
            if(!dust)return;
            dust.Play();
            var box=GetComponent<BoxCollider>();
            float strength=Mathf.Clamp(impactSpeed/7,.55f,1.5f);
            // === 从四条底边采样，而不是从物体中心发射，形成真实的接缝喷尘 ===
            for(int i=0;i<dustCount;i++)
            {
                EdgePoint(box,i%4,out var point,out var direction);
                point.y=surfaceY+.055f;
                var emission=new ParticleSystem.EmitParams
                {
                    position=point,
                    velocity=direction*Random.Range(.7f,2.5f)*strength+Vector3.up*Random.Range(.15f,.65f),
                    startLifetime=Random.Range(1.1f,2.4f),
                    startSize=Random.Range(.24f,.65f)*strength,
                    rotation=Random.Range(0,360f),
                    startColor=Color.Lerp(new Color(.58f,.52f,.43f,.42f),new Color(.77f,.71f,.60f,.52f),Random.value)
                };
                dust.Emit(emission,1);
            }
            if(!debris)return;
            debris.Play();
            for(int i=0;i<24;i++)
            {
                EdgePoint(box,i%4,out var point,out var direction);point.y=surfaceY+.07f;
                debris.Emit(new ParticleSystem.EmitParams
                {
                    position=point,velocity=direction*Random.Range(.8f,2)*strength+Vector3.up*Random.Range(.6f,1.4f),
                    startLifetime=Random.Range(.3f,.65f),startSize=Random.Range(.025f,.06f),
                    startColor=new Color(.5f,.44f,.35f,.8f)
                },1);
            }
        }
        private void EdgePoint(BoxCollider box,int side,out Vector3 point,out Vector3 direction)
        {
            Vector3 half=box.size*.5f;
            bool xEdge=side<2;float sign=side%2==0?1:-1;
            var local=xEdge?new Vector3(sign*half.x,-half.y,Random.Range(-half.z,half.z)):
                new Vector3(Random.Range(-half.x,half.x),-half.y,sign*half.z);
            point=transform.TransformPoint(box.center+local);
            direction=transform.TransformDirection(xEdge?new Vector3(sign,0,0):new Vector3(0,0,sign));
            direction.y=0;direction.Normalize();point+=direction*.035f;
        }
        public void ResetEffect()
        {
            nextImpact=0;ImpactCount=0;
            if(dust)dust.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            if(debris)debris.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}
