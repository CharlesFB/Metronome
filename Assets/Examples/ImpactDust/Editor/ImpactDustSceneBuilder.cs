using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace FB.Metronome.Examples.ImpactDust.Editor
{
    public static class ImpactDustSceneBuilder
    {
        private const string Root="Assets/Examples/ImpactDust";
        [MenuItem("Tools/Metronome/Examples/Create Impact Dust Scene")]
        public static void Create()
        {
            if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            Directory.CreateDirectory(Root+"/Materials");AssetDatabase.Refresh();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var floor=Material("Floor",new Color(.19f,.23f,.25f));
            var dustMaterial=Material("Dust",Color.white,"FB/Examples/Seam Dust");
            var ground=GameObject.CreatePrimitive(PrimitiveType.Cube);ground.name="Landing platform";
            ground.transform.position=new Vector3(0,-.25f,0);ground.transform.localScale=new Vector3(15,.5f,10);
            ground.GetComponent<Renderer>().sharedMaterial=floor;
            var physics=new PhysicMaterial("Non-bouncing contact"){bounciness=0,staticFriction=.8f,dynamicFriction=.7f};
            string physicsPath=AssetDatabase.GenerateUniqueAssetPath(Root+"/Materials/Contact.physicMaterial");
            AssetDatabase.CreateAsset(physics,physicsPath);ground.GetComponent<Collider>().sharedMaterial=physics;
            var demo=new GameObject("Drop sequence [R to replay]").AddComponent<ImpactDustDemo>();
            demo.bodies=new Rigidbody[3];
            Color[] colors={new Color(.25f,.55f,.57f),new Color(.75f,.43f,.23f),new Color(.43f,.47f,.65f)};
            Vector3[] sizes={new Vector3(1.7f,1.5f,1.6f),new Vector3(2.1f,1.1f,1.8f),new Vector3(1.4f,2,1.5f)};
            for(int i=0;i<3;i++)
            {
                var block=GameObject.CreatePrimitive(PrimitiveType.Cube);block.name="Drop block "+(i+1);
                block.transform.position=new Vector3((i-1)*4,3.6f+i*.55f,0);
                block.transform.localScale=sizes[i];block.transform.rotation=Quaternion.Euler(0,(i-1)*12,0);
                block.GetComponent<Renderer>().sharedMaterial=Material("Block "+(i+1),colors[i]);
                block.GetComponent<Collider>().sharedMaterial=physics;
                var body=block.AddComponent<Rigidbody>();body.mass=3+i*2;body.isKinematic=true;
                body.interpolation=RigidbodyInterpolation.Interpolate;body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
                body.constraints=RigidbodyConstraints.FreezeRotation;
                var effect=block.AddComponent<ImpactDustEmitter>();
                effect.dust=Particles(block.transform,"Seam dust",dustMaterial,false);
                effect.debris=Particles(block.transform,"Contact grit",dustMaterial,true);
                demo.bodies[i]=body;
            }
            var camera=new GameObject("Presentation camera",typeof(Camera),typeof(AudioListener)).GetComponent<Camera>();
            camera.transform.position=new Vector3(11,9,-15);camera.transform.LookAt(new Vector3(0,1,0));
            camera.fieldOfView=43;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.055f,.075f,.095f);
            camera.nearClipPlane=.1f;camera.farClipPlane=100;camera.tag="MainCamera";
            var key=new GameObject("Warm key",typeof(Light)).GetComponent<Light>();key.type=LightType.Directional;
            key.transform.rotation=Quaternion.Euler(48,-28,0);key.intensity=1.25f;key.color=new Color(1,.91f,.8f);key.shadows=LightShadows.Soft;
            RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.48f,.53f,.6f);
            var fill=new GameObject("Cool fill",typeof(Light)).GetComponent<Light>();fill.type=LightType.Directional;
            fill.transform.rotation=Quaternion.Euler(35,135,0);fill.intensity=.4f;fill.color=new Color(.65f,.8f,1);
            string path=AssetDatabase.GenerateUniqueAssetPath(Root+"/ImpactDust.unity");
            if(!EditorSceneManager.SaveScene(scene,path))throw new IOException("Failed saving "+path);
            AssetDatabase.SaveAssets();
            Debug.Log("[ImpactDust] Created "+path);
            if(Application.isBatchMode)VerifyAndCapture(demo,camera,path);
        }
        private static Material Material(string name,Color color,string shader="Standard")
        {
            var found=Shader.Find(shader);if(!found)throw new InvalidOperationException("Missing shader "+shader);
            var mat=new Material(found){name=name};if(mat.HasProperty("_Color"))mat.color=color;
            if(mat.HasProperty("_Glossiness"))mat.SetFloat("_Glossiness",.22f);
            AssetDatabase.CreateAsset(mat,AssetDatabase.GenerateUniqueAssetPath(Root+"/Materials/"+name+".mat"));return mat;
        }
        private static ParticleSystem Particles(Transform parent,string name,Material material,bool grit)
        {
            var go=new GameObject(name);go.transform.SetParent(parent,false);
            var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main;main.playOnAwake=false;main.loop=false;main.duration=3;main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.scalingMode=ParticleSystemScalingMode.Shape;main.maxParticles=grit?120:450;main.gravityModifier=grit?1:0;
            var emission=ps.emission;emission.enabled=false;var shape=ps.shape;shape.enabled=false;
            var color=ps.colorOverLifetime;color.enabled=true;
            var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(.35f,0),new GradientAlphaKey(1,.08f),new GradientAlphaKey(.55f,.45f),new GradientAlphaKey(0,1)});
            color.color=gradient;
            var size=ps.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.65f),new Keyframe(.25f,1.2f),new Keyframe(1,2.8f)));
            if(!grit)
            {
                var noise=ps.noise;noise.enabled=true;noise.strength=.12f;noise.frequency=.6f;noise.scrollSpeed=.25f;noise.quality=ParticleSystemNoiseQuality.Low;
                var limit=ps.limitVelocityOverLifetime;limit.enabled=true;limit.limit=.65f;limit.dampen=.12f;
            }
            var renderer=ps.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=material;
            renderer.renderMode=ParticleSystemRenderMode.Billboard;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            return ps;
        }
        public static void VerifyExisting()
        {
            string path=Root+"/ImpactDust.unity";
            EditorSceneManager.OpenScene(path);
            VerifyAndCapture(UnityEngine.Object.FindObjectOfType<ImpactDustDemo>(),Camera.main,path);
        }
        private static void VerifyAndCapture(ImpactDustDemo demo,Camera camera,string scenePath)
        {
            // === 编辑器内手动推进真实物理碰撞，不进入 Play Mode ===
            bool auto=Physics.autoSimulation;Physics.autoSimulation=false;
            try
            {
                foreach(var body in demo.bodies){body.isKinematic=false;body.interpolation=RigidbodyInterpolation.None;}
                Physics.SyncTransforms();
                for(int i=0;i<160;i++)Physics.Simulate(.02f);
                foreach(var body in demo.bodies)
                {
                    var effect=body.GetComponent<ImpactDustEmitter>();
                    if(body.position.y>1.2f || body.position.y<.4f)throw new Exception("Block did not settle on floor");
                    // Editor physics settles bodies but does not dispatch MonoBehaviour collision callbacks.
                    // Exercise the same contact handler explicitly, including speed/normal/cooldown gates.
                    effect.ResetEffect();
                    var contact=new Vector3(body.position.x,0,body.position.z);
                    if(effect.TryEmitImpact(contact,Vector3.up,.1f) || effect.TryEmitImpact(contact,Vector3.right,8))
                        throw new Exception("Invalid contact emitted dust");
                    if(!effect.TryEmitImpact(contact,Vector3.up,8) || effect.TryEmitImpact(contact,Vector3.up,8))
                        throw new Exception("Contact emission or cooldown failed");
                    effect.dust.Simulate(.16f,false,false,true);effect.debris.Simulate(.16f,false,false,true);
                    if(effect.dust.particleCount<1)throw new Exception("Missing seam particles");
                }
                var target=new RenderTexture(1440,900,24);var previous=RenderTexture.active;
                camera.targetTexture=target;camera.Render();RenderTexture.active=target;
                var image=new Texture2D(1440,900,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1440,900),0,0);image.Apply();
                Directory.CreateDirectory("Docs/imgs");File.WriteAllBytes("Docs/imgs/impact-dust-preview.png",image.EncodeToPNG());
                camera.targetTexture=null;RenderTexture.active=previous;UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(target);
                Debug.Log("[ImpactDust] VERIFIED: 3 physical landings, contact-handler gates, particles and preview capture (no PlayMode callbacks)");
            }
            finally {Physics.autoSimulation=auto;EditorSceneManager.OpenScene(scenePath);}
        }
    }
}
