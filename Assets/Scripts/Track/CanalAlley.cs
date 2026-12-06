using System.Collections.Generic;
using UnityEngine;

namespace ZenlessRunner
{
    // Independent geometry batches keep the stairs, rails and windows inexpensive to render.
    internal sealed class CanalAlley : MonoBehaviour
    {
        readonly Dictionary<string, List<CombineInstance>> batches = new();
        readonly List<Mesh> meshes = new();
        Mesh cube;

        public static void Build(Transform parent, float z, Material wall, Material glow)
        {
            var alley = new GameObject("Canal service alley").AddComponent<CanalAlley>();
            alley.transform.SetParent(parent, false);
            alley.transform.localPosition = new Vector3(-17.2f, .085f, z - 3.8f);
            var template = GameObject.CreatePrimitive(PrimitiveType.Cube);
            alley.cube = template.GetComponent<MeshFilter>().sharedMesh;
            template.SetActive(false);
            Destroy(template);
            alley.Model();
            alley.Finish("Plaster", wall, new Color(.51f,.49f,.46f));
            alley.Finish("Base", wall, new Color(.28f,.36f,.35f));
            alley.Finish("Steel", wall, new Color(.20f,.24f,.26f));
            alley.Finish("Zinc", wall, new Color(.49f,.53f,.53f));
            alley.Finish("Brick", wall, new Color(.52f,.32f,.24f));
            alley.Finish("Glass", wall, new Color(.29f,.37f,.40f));
            alley.Finish("Warm", glow, new Color(.83f,.57f,.32f));
        }

        void Box(string key, Vector3 center, Vector3 size, Quaternion rotation)
        {
            if (!batches.TryGetValue(key, out var list))
                batches.Add(key, list = new List<CombineInstance>());
            list.Add(new CombineInstance {mesh = cube, transform = Matrix4x4.TRS(center,rotation,size)});
        }

        void Block(string key, float x,float y,float z,float w,float h,float d) =>
            Box(key,new Vector3(x,y,z),new Vector3(w,h,d),Quaternion.identity);

        void Beam(string key, Vector3 a, Vector3 b, float thickness)
        {
            var delta = b-a;
            Box(key,(a+b)*.5f,new Vector3(thickness,delta.magnitude,thickness),
                Quaternion.FromToRotation(Vector3.up,delta));
        }

        void Model()
        {
            Block("Base",0,1.72f,0,7.4f,3.44f,8.4f);
            Block("Plaster",0,5.60f,0,7.4f,4.32f,8.4f);
            Block("Zinc",0,3.45f,0,7.58f,.19f,8.55f);
            Block("Steel",0,7.81f,0,7.66f,.17f,8.65f);
            Block("Base",-.9f,8.40f,1.3f,3,1.10f,3.4f);
            Block("Zinc",-.9f,8.99f,1.3f,3.25f,.12f,3.60f);
            for(int i=0;i<4;i++)
            {
                float z=-3.06f+i*2.03f;
                Block("Steel",3.71f,5.64f,z,.16f,1.98f,1.65f);
                Block(i==0 || i==2 ? "Warm":"Glass",3.81f,5.67f,z,.055f,1.74f,1.45f);
                Block("Steel",3.85f,5.67f,z,.07f,1.77f,.055f);
                Block("Steel",3.85f,6.08f,z,.07f,.07f,1.48f);
                Block("Zinc",3.86f,4.62f,z,.36f,.12f,1.81f);
            }
            Block("Steel",2.28f,4.66f,-4.25f,1.27f,2.42f,.13f);
            Block("Brick",2.28f,4.66f,-4.34f,1.13f,2.25f,.09f);
            Block("Warm",2.28f,5.05f,-4.41f,.66f,.67f,.04f);
            Block("Steel",2.30f,3.43f,-4.95f,1.80f,.16f,1.52f);
            for(int i=0;i<18;i++)
                Block("Zinc",7.40f-i*.25f,(i+1)*.19f,-4.97f,.31f,.075f,1.25f);
            foreach(float z in new[]{-5.57f,-4.37f})
            {
                Beam("Steel",new Vector3(7.54f,.07f,z),new Vector3(3.06f,3.42f,z),.14f);
                Beam("Steel",new Vector3(7.4f,1.20f,z),new Vector3(3.15f,4.44f,z),.07f);
                for(int i=0;i<18;i+=4)
                    Block("Steel",7.4f-i*.25f,(i+1)*.19f+.50f,z,.055f,1,.055f);
            }
            Block("Steel",2.30f,4.44f,-5.59f,1.76f,.075f,.075f);
            Block("Steel",1.50f,3.94f,-5.59f,.07f,1,.07f);
            Block("Zinc",3.85f,3.80f,3.94f,.12f,7.60f,.12f);
            Block("Steel",2.50f,0.08f,-6.14f,10.3f,.14f,.23f);
            Block("Steel",2.28f,6.20f,-4.48f,1.72f,.15f,.66f);
        }

        void Finish(string key, Material material, Color tint)
        {
            var mesh = new Mesh {name="Alley "+key};
            mesh.CombineMeshes(batches[key].ToArray());
            meshes.Add(mesh);
            var part = new GameObject(key);
            part.transform.SetParent(transform,false);
            part.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            var props=new MaterialPropertyBlock();
            props.SetColor("_BaseColor",tint);
            if(key=="Warm") props.SetColor("_EmissionColor",tint*.46f);
            renderer.SetPropertyBlock(props);
        }

        void OnDestroy()
        {
            foreach(var mesh in meshes) Destroy(mesh);
        }
    }
}
