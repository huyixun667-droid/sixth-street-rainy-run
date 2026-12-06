using UnityEngine;

namespace ZenlessRunner
{
    // Built once per pooled segment. All trim is scenery, outside the track colliders.
    internal static class SampleStreetShops
    {
        private static readonly int Tint = Shader.PropertyToID("_BaseColor");
        private static readonly int LegacyTint = Shader.PropertyToID("_Color");
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");

        private static MeshRenderer Box(Transform root, string name, Vector3 position, Vector3 size,
            Material material, Color color, float emission = 0f, Texture detail = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(root, false);
            go.transform.localPosition = position;
            go.transform.localScale = size;
            var collider = go.GetComponent<Collider>();
            collider.enabled = false;
            Object.Destroy(collider);
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            var properties = new MaterialPropertyBlock();
            properties.SetColor(Tint, color);
            properties.SetColor(LegacyTint, color);
            properties.SetColor(Emission, color * emission);
            if (detail != null) properties.SetTexture("_BaseMap", detail);
            renderer.SetPropertyBlock(properties);
            return renderer;
        }

        public static void Build(Transform parent, int side, float z, Material masonry, Material steel, Material glow)
        {
            var root = new GameObject(side < 0 ? "Corner Diner" : "Canal Repair Shop").transform;
            root.SetParent(parent, false);
            root.localPosition = new Vector3(side * 8.05f, 0.08f, z);
            root.localRotation = Quaternion.Euler(0f, side * 90f, 0f);
            var slate = new Color(.32f,.36f,.39f);
            var warm = new Color(.98f,.69f,.37f);
            var iron = new Color(.19f,.21f,.22f);
            var teal = new Color(.22f,.43f,.42f);
            bool diner = side < 0;
            float width = diner ? 7.6f : 9.8f;
            float height = diner ? 8.0f : 6.65f;
            var plaster = Resources.Load<Texture2D>("RepairShop/Plaster");
            Box(root,"Recessed building shell",new Vector3(0,height/2,3.65f),new Vector3(width,height,4.4f),masonry,slate,0f,plaster);
            Box(root,"Upper floor overhang",new Vector3(0,(height+3.45f)/2,1.65f),new Vector3(width,height-3.45f,3.5f),masonry,slate,0f,plaster);
            Box(root,"Roof coping",new Vector3(0,height,1.6f),new Vector3(width+.24f,.18f,3.65f),steel,iron);
            for(int i=0;i<3;i++)
            {
                float x=(i-1)*width*.31f;
                Box(root,"Upstairs window frame",new Vector3(x,5.15f,-.17f),new Vector3(width*.23f,1.45f,.12f),steel,iron);
                Color glassTint = i == 1 ? new Color(.65f,.69f,.71f) : new Color(.97f,.80f,.63f);
                var glass = Box(root,"Upstairs window",new Vector3(x,5.16f,-.245f),
                    new Vector3(width*.21f,1.27f,.04f),masonry,glassTint,0f,
                    Resources.Load<Texture2D>("RepairShop/WorkshopGlass"));
                glass.transform.localRotation = Quaternion.Euler(0f, 0f, 180f);
                Box(root, "Drip sill", new Vector3(x, 4.39f, -.27f), new Vector3(width * .245f, .12f, .32f), masonry, slate);
                Box(root, "Window transom", new Vector3(x, 5.49f, -.28f), new Vector3(width * .21f, .06f, .06f), steel, iron);
                Box(root,"Mullion",new Vector3(x,5.15f,-.28f),new Vector3(.065f,1.32f,.055f),steel,iron);
            }
            AddBuildingServices(root, side, width, height, steel, masonry);
            foreach(int end in new[]{-1,1})
                Box(root,"Shop pier",new Vector3(end*(width/2-.18f),1.72f,.66f),new Vector3(.36f,3.44f,1.8f),masonry,slate);
            if(diner)
            {
                var red = new Color(.59f,.23f,.17f);
                Box(root,"Tile wainscot",new Vector3(0,.44f,.16f),new Vector3(width-.7f,.86f,.32f),masonry,teal);
                for(int i=0;i<3;i++)
                {
                    float x=(i-1)*2.14f;
                    Box(root,"Lit display",new Vector3(x,1.65f,.34f),new Vector3(2.02f,1.5f,.12f),glow,warm,.62f);
                    Box(root,"Display shelf",new Vector3(x,1.43f,.22f),new Vector3(2.05f,.07f,.18f),steel,iron);
                    for(int jar=0;jar<3;jar++)
                        Box(root,"Counter tin",new Vector3(x-.67f+jar*.46f,1.59f,.13f),new Vector3(.22f,.26f+.06f*jar,.16f),masonry,jar==1 ? teal : red);
                }
                var awning=Box(root,"Canvas awning",new Vector3(0,2.98f,-.44f),new Vector3(width+.12f,.15f,1.48f),masonry,red);
                awning.transform.localRotation=Quaternion.Euler(-12f,0,0);
                Box(root,"Canvas valance",new Vector3(0,2.76f,-1.13f),new Vector3(width+.12f,.22f,.09f),masonry,red);
            }
            else
            {
                var sign = Box(root, "Enamel repair sign", new Vector3(0, 3.98f, -.30f),
                    new Vector3(5.9f, .99f, .17f), masonry, Color.white, 0f, Resources.Load<Texture2D>("RepairShop/Sign"));
                sign.transform.localRotation = Quaternion.Euler(0f, 0f, 180f);
                foreach (int end in new[] { -1, 1 })
                {
                    float x = end * (width * .5f - .39f);
                    Box(root, "Shutter guide", new Vector3(x, 1.85f, -.26f),
                        new Vector3(.17f, 3.7f, .24f), steel, iron);
                    Box(root, "Guide foot", new Vector3(x, .4f, -.28f),
                        new Vector3(.29f, .8f, .28f), steel, new Color(.71f, .49f, .21f));
                }
                Box(root, "Shutter bottom rail", new Vector3(0, 2.29f, -.19f),
                    new Vector3(width-.7f, .09f, .19f), steel, iron);
                Box(root,"Ribbed roller shutter",new Vector3(0,2.93f,-.15f),new Vector3(width-.73f,1.23f,.12f),masonry,Color.white,0f,Resources.Load<Texture2D>("RepairShop/Shutter"));
                for(int rib=0;rib<8;rib++)
                    Box(root,"Shutter seam",new Vector3(0,2.39f+rib*.15f,-.225f),new Vector3(width-.82f,.027f,.04f),steel,new Color(.14f,.29f,.29f));
                Box(root,"Pegboard",new Vector3(-1.85f,1.58f,1.40f),new Vector3(3.4f,1.55f,.085f),masonry,iron);
                for(int tool=0;tool<9;tool++)
                {
                    float x=-3.27f+tool*.35f;
                    Box(root,"Hanging spanner",new Vector3(x,1.78f,1.32f),new Vector3(.07f,.32f+.10f*(tool%3),.04f),steel,new Color(.66f,.63f,.56f));
                }
                Box(root,"Workbench",new Vector3(-1.82f,.91f,.81f),new Vector3(3.8f,.15f,1.05f),masonry,new Color(.49f,.31f,.19f));
                Box(root,"Tool cabinet",new Vector3(-2.64f,.43f,.84f),new Vector3(1.4f,.82f,.89f),steel,new Color(.51f,.24f,.16f));
                for(int j=0;j<4;j++) Box(root,"Drawer pull",new Vector3(-2.64f,.2f+.16f*j,.38f),new Vector3(.98f,.03f,.05f),steel,iron);
                var lamp = new GameObject("Workbench warm light").AddComponent<Light>();
                lamp.transform.SetParent(root, false);
                lamp.transform.localPosition = new Vector3(-1.65f, 2.05f, .35f);
                lamp.type = LightType.Point;
                lamp.color = new Color(1f, .70f, .41f);
                lamp.intensity = 5f;
                lamp.range = 4.8f;
                lamp.shadows = LightShadows.None;
                Box(root,"Bench light",new Vector3(-1.85f,2.19f,1.15f),new Vector3(2.7f,.09f,.15f),glow,warm,1.3f);
            }
        }

        private static void AddBuildingServices(Transform root, int side, float width, float height, Material steel, Material masonry)
        {
            Color oxide = new Color(.32f, .27f, .23f);
            Color zinc = new Color(.52f, .53f, .48f);
            Color iron = new Color(.19f, .22f, .23f);
            float edge = side * (width * .5f - .16f);
            Box(root, "Rain leader", new Vector3(edge, height * .5f, -.28f),
                new Vector3(.13f, height, .13f), steel, oxide);
            for (float y = 1.1f; y < height; y += 2.1f)
                Box(root, "Pipe strap", new Vector3(edge, y, -.25f),
                    new Vector3(.22f, .055f, .20f), steel, zinc);
            Box(root, "Flashing above canopy", new Vector3(0, 3.48f, -.17f),
                new Vector3(width + .12f, .10f, .22f), steel, zinc);
            // Put the condenser on the side facing approaching runners.
            float endWall = side * (width * .5f + .02f);
            Box(root, "Wall condenser", new Vector3(endWall + side * .23f, 4.66f, 1.35f),
                new Vector3(.46f, .88f, 1.43f), masonry, zinc);
            for (int row = 0; row < 6; row++)
                Box(root, "Condenser louver", new Vector3(endWall + side * .48f, 4.39f + .10f * row, 1.35f),
                    new Vector3(.045f, .048f, 1.12f), steel, iron);
            Box(root, "Service line", new Vector3(endWall + side * .09f, 3.94f, 2.37f),
                new Vector3(.10f, .10f, 2.1f), steel, oxide);
            Box(root, "Utility riser", new Vector3(endWall + side * .09f, 2.66f, 3.39f),
                new Vector3(.12f, 2.64f, .12f), steel, oxide);
        }
        public static void Gantry(Transform parent,float z, Material steel, Material glow)
        {
            var t=new GameObject("Service gantry").transform;
            t.SetParent(parent,false);
            t.localPosition=new Vector3(0,0,z);
            Color iron=new Color(.23f,.27f,.29f);
            foreach(int side in new[]{-1,1})
            {
                Box(t,"Column",new Vector3(side*6.95f,3.3f,0),new Vector3(.25f,6.6f,.30f),steel,iron);
                Box(t,"Column footing",new Vector3(side*6.95f,.32f,0),new Vector3(.52f,.64f,.60f),steel,iron);
                Box(t, "Suspended light casing", new Vector3(side * 3.72f, 5.96f, -.1f),
                    new Vector3(1.72f, .17f, .32f), steel, iron);
                Box(t, "Amber diffuser", new Vector3(side * 3.72f, 5.88f, -.18f),
                    new Vector3(1.52f, .087f, .22f), glow, new Color(1f, .61f, .19f), 3.2f);
            }
            // Two insulated feeders droop between clamp points in the central span.
            var cableTint = new MaterialPropertyBlock();
            cableTint.SetColor("_BaseColor", new Color(.105f, .11f, .125f));
            for (int wire = 0; wire < 2; wire++)
            {
                var cable = new GameObject("Suspended electrical cable").AddComponent<LineRenderer>();
                cable.transform.SetParent(t, false);
                cable.useWorldSpace = false;
                cable.sharedMaterial = steel;
                cable.SetPropertyBlock(cableTint);
                cable.generateLightingData = true;
                cable.widthMultiplier = .045f;
                cable.numCornerVertices = 2;
                cable.positionCount = 17;
                for (int j = 0; j < cable.positionCount; j++)
                {
                    float u = j / 16f;
                    float sag = 4f * u * (1f - u) * (.53f + wire * .18f);
                    float x = Mathf.Lerp(-3.05f + wire * .75f, 3.10f + wire * .28f, u);
                    cable.SetPosition(j, new Vector3(x, 6.13f - sag, -.16f + wire * .19f));
                }
            }
            for(int h=0;h<2;h++) Box(t,"Truss chord",new Vector3(0,6.1f+h*.58f,0),new Vector3(14.15f,.13f,.29f),steel,iron);
            for(int i=0;i<14;i++)
            {
                var brace=Box(t,"Web brace",new Vector3(-6.5f+i,6.39f,0),new Vector3(1.17f,.09f,.15f),steel,iron);
                brace.transform.localRotation=Quaternion.Euler(0,0,(i%2==0 ? 1 : -1)*30f);
            }
        }
    }
}
