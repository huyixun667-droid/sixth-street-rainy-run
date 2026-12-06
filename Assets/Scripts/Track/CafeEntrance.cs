using UnityEngine;

namespace ZenlessRunner
{
    public static class CafeEntrance
    {
        public static void Build(Transform parent, float z, Material steel, Material warm)
        {
            var root = new GameObject("Cafe entrance").transform;
            root.SetParent(parent, false);
            var shop = parent.Find("BuildingAnchor_L_1");
            if (shop == null) shop = parent.Find("Corner Diner");
            float frontage = -7.72f;
            if (shop != null)
            {
                var parts = shop.GetComponentsInChildren<MeshRenderer>();
                if (parts.Length > 0)
                {
                    var bounds = parts[0].bounds;
                    for (int i = 1; i < parts.Length; i++) bounds.Encapsulate(parts[i].bounds);
                    frontage = parent.InverseTransformPoint(bounds.max).x;
                }
            }
            var pavement = parent.Find("Sidewalk_L");
            float ground = pavement == null ? .085f :
                parent.InverseTransformPoint(pavement.GetComponent<Renderer>().bounds.max).y;
            root.localPosition = new Vector3(Mathf.Clamp(frontage, -9f, -6.55f), ground, z);
            Color wood = new Color(.44f, .27f, .16f);
            Color amber = new Color(1f, .67f, .35f);
            var board = new GameObject("Standing menu").transform;
            board.SetParent(root, false);
            board.localPosition = new Vector3(.55f, 0f, -1.65f);
            board.localRotation = Quaternion.Euler(0f, -24f, 0f);
            Piece(board, "Timber frame", new Vector3(0f, .57f, 0f),
                new Vector3(.63f, .86f, .08f), steel, wood);
            Piece(board, "Slate", new Vector3(0f, .57f, -.049f),
                new Vector3(.55f, .76f, .02f), steel, new Color(.12f, .21f, .2f));
            for (int i = 0; i < 4; i++)
                Piece(board, "Chalk line", new Vector3(-.035f, .81f - .12f * i, -.065f),
                    new Vector3(i % 2 == 0 ? .29f : .39f, .018f, .012f), steel, new Color(.82f, .76f, .61f));
            foreach (int side in new[] { -1, 1 })
            {
                Piece(board, "Stand", new Vector3(side * .26f, .12f, .055f),
                    new Vector3(.06f, .24f, .17f), steel, wood);
            }
            var light = new GameObject("Window spill").AddComponent<Light>();
            light.transform.SetParent(root, false);
            light.transform.localPosition = new Vector3(.24f, 1.72f, -.6f);
            light.type = LightType.Point;
            light.color = amber;
            light.intensity = 2.6f;
            light.range = 3.6f;
            light.shadows = LightShadows.None;
        }

        private static void Piece(Transform parent, string name, Vector3 position, Vector3 size, Material material, Color tint)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = size;
            var collider = go.GetComponent<Collider>();
            collider.enabled = false;
            Object.Destroy(collider);
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", tint);
            r.SetPropertyBlock(block);
        }
    }
}
