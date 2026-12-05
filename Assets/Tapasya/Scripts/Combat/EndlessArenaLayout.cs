using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace Tapasya.Combat
{
    internal sealed class EndlessArenaLayout
    {
        private static readonly Vector3[] CavernSpawns =
        {
            new(-10, 0, 11), new(10, 0, -9), new(10, 0, 11), new(-10, 0, -9),
            new(-14, 0, 0), new(14, 0, 0), new(-4, 0, 12), new(4, 0, 12),
            new(-7, 0, -11), new(7, 0, -11)
        };
        private static readonly Vector3[] TerraceSpawns =
        {
            new(-8, 0, 0), new(8, 4, 16), new(8, 0, 0), new(-8, 4, 16),
            new(-11, 0, -5), new(11, 4, 20), new(11, 0, -5), new(-11, 4, 20),
            new(-4, 0, -2), new(4, 4, 23)
        };

        private readonly GameObject root;
        private readonly NavMeshData navigation;
        private readonly Vector3[] spawns;
        private readonly Mesh cliff, mountain;
        private readonly List<Renderer> ceiling = new();
        private Mesh terraceMesh, dryTreeMesh;
        public Vector3 Entry { get; }
        public float FallHeight => root.transform.position.y - 12;

        public EndlessArenaLayout(Transform parent, int location, Material cavern, Material rock, Material ground,
            Mesh cliff, Mesh mountain, Material mountainBackdrop, Material dryBark, bool prepareBake = false)
        {
            this.cliff = cliff;
            this.mountain = mountain;
            bool underground = location == 1;
            string layoutName = underground ? "Patal Lok" : "Himalayas";
            var authored = parent.Find(layoutName);
            root = authored ? authored.gameObject : new GameObject(layoutName);
            if (!authored)
            {
                root.transform.SetParent(parent);
                root.transform.position = underground ? new Vector3(-512, -70, 0) : new Vector3(512, 90, 0);
                if (underground) BuildCavern(cavern);
                else BuildTerraces(rock, ground, mountainBackdrop, dryBark ? dryBark : rock);
            }
            if (underground)
                foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                    if (renderer.name == "Cavern roof" || renderer.name == "Cavern ceiling rock")
                        ceiling.Add(renderer);
            if (underground && !root.transform.Find("Magma and mineral deposits")) AddCavernDetails(prepareBake);
            if (!underground && !root.transform.Find("Invisible terrace boundary")) AddTerraceBoundary();
            root.SetActive(true);
            spawns = underground ? CavernSpawns : TerraceSpawns;
            Entry = root.transform.TransformPoint(new Vector3(0, .15f, -6));
            if (prepareBake) return;

            var surface = root.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.overrideVoxelSize = true;
            surface.voxelSize = .15f;
            surface.BuildNavMesh();
            navigation = surface.navMeshData;
        }

        public Vector3 Spawn(int index) => root.transform.TransformPoint(spawns[index % spawns.Length] + Vector3.up * .15f);
        public void SetActive(bool active) => root.SetActive(active);
        public void SetCeilingVisible(bool visible)
        {
            foreach (var renderer in ceiling) renderer.forceRenderingOff = !visible;
        }

        public void Dispose()
        {
            if (navigation) Object.Destroy(navigation);
            if (terraceMesh) Object.Destroy(terraceMesh);
            if (dryTreeMesh) Object.Destroy(dryTreeMesh);
            foreach (var asset in temporaryCavernAssets) Object.Destroy(asset);
        }

        private void BuildCavern(Material stone)
        {
            Block("Cavern floor", new(0, -1, 0), new(36, 2, 32), stone);
            Block("Cavern roof", new(0, 11, 0), new(40, 2, 36), stone);
            Block("North wall", new(0, 5, 16), new(36, 12, 2), stone);
            Block("South wall", new(0, 5, -16), new(36, 12, 2), stone);
            Block("East wall", new(18, 5, 0), new(2, 12, 34), stone);
            Block("West wall", new(-18, 5, 0), new(2, 12, 34), stone);
            for (int side = -1; side <= 1; side += 2)
            {
                Rock("Staggered rock buttress", cliff, new(side * 8, 4, side * 4), new(4, 12, 5), stone,
                    Quaternion.Euler(7 * side, 18 * side, 8 * side), true);
                for (int i = 0; i < 4; i++)
                {
                    Rock("Rough cavern wall", cliff, new(side * 16.5f, 4, i * 8 - 12), new(5, 12, 10),
                        stone, Quaternion.Euler(i * 7, side * (80 + i * 10), i * 4), true);
                    Rock("Cavern ceiling rock", cliff, new(side * 8, 10, i * 8 - 12), new(12, 5, 9),
                        stone, Quaternion.Euler(15, i * 42, 25));
                }
                Lamp(new(side * 12, 3, 11), new Color(.3f, .66f, 1), 12);
                Lamp(new(side * 13, 3, -9), new Color(1, .49f, .22f), 12);
            }
            Lamp(new(0, 5, 3), new Color(.58f, .5f, .85f), 19);
            Lamp(new(0, 4, -9), new Color(.73f, .71f, .85f), 13);
        }

        private void AddCavernDetails(bool prepareBake)
        {
            var details = new GameObject("Magma and mineral deposits").transform;
            details.SetParent(root.transform, false);
            var magma = StoreMaterial("Patal Magma", Shader.Find("Tapasya/Patal Magma"), Color.white, 0, Color.black, prepareBake);
            var gold = StoreMaterial("Patal Gold", Shader.Find("Universal Render Pipeline/Lit"),
                new Color(.88f, .51f, .11f), .6f, new Color(.32f, .12f, .018f), prepareBake);
            var crystal = StoreMaterial("Patal Crystal", Shader.Find("Universal Render Pipeline/Lit"),
                new Color(.15f, .72f, .63f), .3f, new Color(.22f, 1.8f, 1.25f), prepareBake);

            for (int side = -1; side <= 1; side += 2)
            {
                string name = side < 0 ? "West magma channel" : "East magma channel";
                var channel = new GameObject(name);
                channel.transform.SetParent(details, false);
                var mesh = LoadCavernAsset<Mesh>(name, "asset", prepareBake);
                if (!mesh)
                {
                    const int segments = 40;
                    var vertices = new Vector3[(segments + 1) * 2];
                    var uv = new Vector2[vertices.Length];
                    var triangles = new int[segments * 6];
                    for (int i = 0; i <= segments; i++)
                    {
                        float z = Mathf.Lerp(-15, 15, i / (float)segments);
                        float x = ChannelCenter(side, z);
                        float width = .75f + .26f * Mathf.Sin(z * .82f);
                        int v = i * 2;
                        vertices[v] = new Vector3(x - width, .032f, z);
                        vertices[v + 1] = new Vector3(x + width, .032f, z);
                        uv[v] = new Vector2(0, z * .66f);
                        uv[v + 1] = new Vector2(1, z * .66f);
                        if (i == segments) continue;
                        int t = i * 6;
                        triangles[t] = v; triangles[t + 1] = v + 2; triangles[t + 2] = v + 1;
                        triangles[t + 3] = v + 1; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
                    }
                    mesh = new Mesh { name = name, vertices = vertices, uv = uv, triangles = triangles };
                    mesh.RecalculateNormals();
                    StoreCavernAsset(mesh, name, "asset", prepareBake);
                }
                channel.AddComponent<MeshFilter>().sharedMesh = mesh;
                var surface = channel.AddComponent<MeshRenderer>();
                surface.sharedMaterial = magma;
                surface.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                for (int i = 0; i < 4; i++)
                {
                    float z = -11 + i * 7.5f;
                    float x = ChannelCenter(side, z);
                    if (prepareBake) AddLight("Magma bounce", new Vector3(x, 1.4f, z), new Color(1, .25f, .055f), 7, 7);
                    Vector3 deposit = new Vector3(x - side * 1.35f, 0, z + 1.1f);
                    for (int shard = 0; shard < 6; shard++)
                        AddMineral("Gold vein", deposit + new Vector3(shard * .12f, .04f, Mathf.Sin(shard) * .18f),
                            new Vector3(.07f + shard * .014f, .12f, .29f), Quaternion.Euler(12, 29 + shard * 17, 18), gold);
                    if (i % 2 != 0) continue;
                    for (int shard = 0; shard < 3; shard++)
                        AddMineral("Luminous crystal", deposit + new Vector3(-side * shard * .17f, .23f, .14f * shard),
                            new Vector3(.16f, .5f - shard * .08f, .16f), Quaternion.Euler(13, 45 + shard * 23, side * (13 + shard * 15)), crystal);
                    if (prepareBake) AddLight("Crystal bounce", deposit + Vector3.up * .8f, new Color(.22f, 1, .77f), 4, 4);
                }
            }

            static float ChannelCenter(int side, float z) => side * (13.8f + Mathf.Sin(z * .27f) * 1.4f);

            void AddMineral(string name, Vector3 position, Vector3 scale, Quaternion rotation, Material material)
            {
                var shard = GameObject.CreatePrimitive(PrimitiveType.Cube);
                shard.name = name;
                var collider = shard.GetComponent<BoxCollider>();
                collider.enabled = false;
                if (Application.isPlaying) Object.Destroy(collider);
                else Object.DestroyImmediate(collider);
                shard.transform.SetParent(details, false);
                shard.transform.SetLocalPositionAndRotation(position, rotation);
                shard.transform.localScale = scale;
                shard.GetComponent<MeshRenderer>().sharedMaterial = material;
            }

            void AddLight(string name, Vector3 position, Color color, float range, float intensity)
            {
                var light = new GameObject(name).AddComponent<Light>();
                light.transform.SetParent(details, false);
                light.transform.localPosition = position;
                light.type = LightType.Point;
#if UNITY_EDITOR
                light.lightmapBakeType = LightmapBakeType.Baked;
#endif
                light.color = color;
                light.range = range;
                light.intensity = intensity;
            }
        }

        private Material StoreMaterial(string name, Shader shader, Color color, float metallic, Color emission, bool prepareBake)
        {
            var material = LoadCavernAsset<Material>(name, "mat", prepareBake);
            if (material) return material;
            material = new Material(shader) { name = name };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            if (material.HasProperty("_EmissionColor") && emission.maxColorComponent > 0)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", emission);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            }
            StoreCavernAsset(material, name, "mat", prepareBake);
            return material;
        }

        private const string CavernAssetFolder = "Assets/Tapasya/Scenes/ForestArena/BakeMeshes";
        private readonly List<Object> temporaryCavernAssets = new();

        private static T LoadCavernAsset<T>(string name, string extension, bool prepareBake) where T : Object
        {
#if UNITY_EDITOR
            if (prepareBake) return UnityEditor.AssetDatabase.LoadAssetAtPath<T>($"{CavernAssetFolder}/{name}.{extension}");
#endif
            return null;
        }

        private void StoreCavernAsset(Object asset, string name, string extension, bool prepareBake)
        {
#if UNITY_EDITOR
            if (prepareBake)
            {
                UnityEditor.AssetDatabase.CreateAsset(asset, $"{CavernAssetFolder}/{name}.{extension}");
                return;
            }
#endif
            temporaryCavernAssets.Add(asset);
        }

        private void BuildTerraces(Material rock, Material ground, Material mountainBackdrop, Material dryBark)
        {
            var shelf = BuildMountainShelf(rock, ground);
            AddTerraceScenery(shelf, rock, dryBark);
            Rock("Lower mountain face", cliff, new(0, -16, -4), new(35, 25, 24), rock, Quaternion.identity);
            Rock("Upper mountain face", cliff, new(0, -14, 18), new(34, 28, 18), rock, Quaternion.Euler(0, 180, 0));
            for (int side = -1; side <= 1; side += 2)
            {
                Rock("Ridge outcrop", cliff, new(side * 13, 5, 24), new(4, 5, 4), rock,
                    Quaternion.Euler(15, 35, 12 * side), true);
                Rock("Exposed terrace rock", cliff, new(side * 8, -3, 12), new(10, 9, 9), rock,
                    Quaternion.Euler(0, 34 * side, 0));
                Rock("Wind-worn ledge", cliff, new(side * 13, -.7f, -8), new(4, 2.2f, 5), rock,
                    Quaternion.Euler(12, side * 37, 4), true);
                Rock("Distant Himalayan peak", mountain, new(side * 48, -12, 70),
                    new(75, 53, 65), mountainBackdrop, Quaternion.Euler(0, side * 38, 0));
            }
            Rock("Far Himalayan peak", mountain, new(3, 2, 114), new(112, 87, 82),
                mountainBackdrop, Quaternion.Euler(0, 12, 0));
        }

        private void AddTerraceBoundary()
        {
            var boundary = new GameObject("Invisible terrace boundary");
            boundary.transform.SetParent(root.transform, false);
            var modifier = boundary.AddComponent<NavMeshModifier>();
            modifier.overrideArea = true;
            modifier.area = NavMesh.GetAreaFromName("Not Walkable");
            modifier.applyToChildren = true;

            var edge = new List<Vector3>();
            for (int i = 0; i <= 24; i++) edge.Add(ShelfPosition(i / 12f - 1, -14));
            for (int z = -13; z <= 26; z++) edge.Add(ShelfPosition(1, z));
            for (int i = 23; i >= 0; i--) edge.Add(ShelfPosition(i / 12f - 1, 26));
            for (int z = 25; z > -14; z--) edge.Add(ShelfPosition(-1, z));

            for (int i = 0; i < edge.Count; i++)
            {
                var start = edge[i];
                var end = edge[(i + 1) % edge.Count];
                var along = Vector3.ProjectOnPlane(end - start, Vector3.up);
                var segment = new GameObject("Boundary segment");
                segment.transform.SetParent(boundary.transform, false);
                segment.transform.SetLocalPositionAndRotation((start + end) * .5f + Vector3.up * 4,
                    Quaternion.LookRotation(along));
                segment.AddComponent<BoxCollider>().size = new Vector3(.3f, 12, along.magnitude + .3f);
            }
        }

        private static Vector3 ShelfPosition(float across, float z)
        {
            float neck = Mathf.Clamp01(1 - Mathf.Abs(z - 8) / 7);
            float center = 2.8f * Mathf.Sin(neck * Mathf.PI * .7f);
            float width = Mathf.Lerp(15.5f, 4.8f, Mathf.SmoothStep(0, 1, neck));
            float rise = 4 * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(2, 14, z));
            float edge = Mathf.Pow(Mathf.Abs(across), 5);
            float x = center + across * (width + edge * Mathf.Sin(z * .86f + across * 3) * 1.25f);
            float rim = (z == -14 || z == 26) ? .95f * Mathf.Sin(x * .7f) : 0;
            float y = rise + (Mathf.PerlinNoise(x * .39f + 17, z * .38f + 20) - .5f) * (.21f + .65f * edge);
            return new Vector3(x, y, z + rim);
        }

        private void AddTerraceScenery(MeshCollider shelf, Material rock, Material dryBark)
        {
            dryTreeMesh = BuildDryTreeMesh();
            Physics.SyncTransforms();

            AddTree(-12.8f, -10.8f, 22, 1f);
            AddTree(13.1f, -1.8f, 152, .86f);
            AddTree(-12.6f, 17.8f, 245, 1.16f);
            AddTree(10.1f, 23.6f, 312, .78f);

            AddBoulder(-11.8f, -3.2f, new(1.6f, 1.05f, 1.25f), 24);
            AddBoulder(-13.2f, -2.4f, new(.62f, .46f, .76f), 74);
            AddBoulder(10.9f, -9.7f, new(2.15f, 1.48f, 1.62f), 155);
            AddBoulder(12.2f, -10.1f, new(.87f, .55f, .92f), 36);
            AddBoulder(-8.9f, 13.7f, new(1.25f, .84f, 1.6f), 106);
            AddBoulder(12.4f, 15.1f, new(2.25f, 1.44f, 1.8f), 62);
            AddBoulder(-8.4f, 24.2f, new(1.94f, 1.28f, 1.58f), 206);

            void AddTree(float x, float z, float yaw, float scale)
            {
                if (!FindGround(x, z, out var position)) return;
                var tree = new GameObject("Dried tree");
                tree.transform.SetParent(root.transform, false);
                tree.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
                tree.transform.localScale = Vector3.one * scale;
                tree.AddComponent<MeshFilter>().sharedMesh = dryTreeMesh;
                tree.AddComponent<MeshRenderer>().sharedMaterial = dryBark;
                var trunk = tree.AddComponent<CapsuleCollider>();
                trunk.center = new Vector3(.06f, 1.17f, 0);
                trunk.radius = .21f;
                trunk.height = 2.7f;
            }

            void AddBoulder(float x, float z, Vector3 size, float yaw)
            {
                if (FindGround(x, z, out var position))
                    Rock("Terrace boulder", cliff, position + Vector3.up * (size.y * .25f), size, rock,
                        Quaternion.Euler(12, yaw, -8), true);
            }

            bool FindGround(float x, float z, out Vector3 position)
            {
                var ray = new Ray(root.transform.TransformPoint(new Vector3(x, 10, z)), Vector3.down);
                bool hitShelf = shelf.Raycast(ray, out var hit, 16);
                position = root.transform.InverseTransformPoint(hit.point);
                return hitShelf;
            }
        }

        private static Mesh BuildDryTreeMesh()
        {
            const int sides = 7;
            var vertices = new List<Vector3>();
            var faces = new List<int>();
            var uv = new List<Vector2>();

            AddLimb(new(0, -.22f, 0), new(.09f, 1.37f, -.08f), .29f, .18f);
            AddLimb(new(.09f, 1.31f, -.08f), new(-.18f, 2.66f, .06f), .184f, .105f);
            AddLimb(new(-.18f, 2.61f, .06f), new(-.03f, 3.75f, .14f), .108f, .017f);
            AddLimb(new(.08f, 1.52f, -.07f), new(.82f, 2.11f, .19f), .111f, .064f);
            AddLimb(new(.79f, 2.08f, .18f), new(1.32f, 2.81f, .09f), .068f, .013f);
            AddLimb(new(.81f, 2.11f, .18f), new(.91f, 2.64f, .63f), .047f, .01f);
            AddLimb(new(-.06f, 2.1f, 0), new(-.8f, 2.59f, -.33f), .101f, .053f);
            AddLimb(new(-.78f, 2.58f, -.32f), new(-1.24f, 3.17f, -.39f), .056f, .012f);
            AddLimb(new(-.79f, 2.58f, -.33f), new(-.88f, 2.87f, -.73f), .038f, .008f);
            AddLimb(new(-.15f, 2.75f, .07f), new(.26f, 3.32f, -.42f), .067f, .033f);
            AddLimb(new(.25f, 3.31f, -.41f), new(.19f, 3.63f, -.66f), .035f, .009f);

            var mesh = new Mesh { name = "Dried Himalayan tree" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(faces, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            return mesh;

            void AddLimb(Vector3 start, Vector3 end, float startRadius, float endRadius)
            {
                int first = vertices.Count;
                var rotation = Quaternion.FromToRotation(Vector3.up, end - start);
                for (int i = 0; i <= sides; i++)
                {
                    float u = (float)i / sides;
                    float angle = u * 2 * Mathf.PI;
                    var radial = rotation * new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                    vertices.Add(start + radial * startRadius);
                    vertices.Add(end + radial * endRadius);
                    uv.Add(new Vector2(u, 0));
                    uv.Add(new Vector2(u, Vector3.Distance(start, end)));
                    if (i == sides) continue;
                    int a = first + i * 2;
                    faces.Add(a); faces.Add(a + 1); faces.Add(a + 2);
                    faces.Add(a + 2); faces.Add(a + 1); faces.Add(a + 3);
                }

                for (int i = 1; i < sides - 1; i++)
                {
                    faces.Add(first + 1); faces.Add(first + 2 * i + 3); faces.Add(first + 2 * i + 1);
                }
            }
        }

        private MeshCollider BuildMountainShelf(Material rock, Material snow)
        {
            const int columns = 25;
            const int rows = 41;
            var vertices = new List<Vector3>(columns * rows);
            var uv = new List<Vector2>(columns * rows);
            var snowLine = new float[columns * rows];
            var snowEdges = new Dictionary<(int, int), int>();
            var stoneFaces = new List<int>();
            var snowFaces = new List<int>();
            for (int row = 0; row < rows; row++)
            {
                float z = row - 14;
                for (int column = 0; column < columns; column++)
                {
                    float across = 2f * column / (columns - 1) - 1;
                    var position = ShelfPosition(across, z);
                    vertices.Add(position);
                    uv.Add(new Vector2(position.x, position.z) / 18);
                    float rimDistance = Mathf.Min(1 - Mathf.Abs(across), Mathf.Min(row, rows - 1 - row) * .13f);
                    snowLine[row * columns + column] = Mathf.PerlinNoise(position.x * .19f + 9, z * .2f + 10)
                        - Mathf.Lerp(.66f, .34f, Mathf.SmoothStep(0, 1, Mathf.Clamp01(rimDistance * 4)));
                }
            }
            for (int row = 0; row < rows - 1; row++)
                for (int column = 0; column < columns - 1; column++)
                {
                    int a = row * columns + column;
                    int b = a + columns;
                    AddSurfaceTriangle(a, b, a + 1);
                    AddSurfaceTriangle(a + 1, b, b + 1);
                }

            var perimeter = new List<int>();
            for (int i = 0; i < columns; i++) perimeter.Add(i);
            for (int i = 1; i < rows; i++) perimeter.Add(i * columns + columns - 1);
            for (int i = columns - 2; i >= 0; i--) perimeter.Add((rows - 1) * columns + i);
            for (int i = rows - 2; i > 0; i--) perimeter.Add(i * columns);
            int skirt = vertices.Count;
            for (int i = 0; i < perimeter.Count; i++)
            {
                var top = vertices[perimeter[i]];
                vertices.Add(top + new Vector3(.55f * Mathf.Sin(i * 1.6f), -4.5f - 1.5f * Mathf.Sin(i * .76f),
                    .55f * Mathf.Cos(i * 1.3f)));
                uv.Add(new Vector2(top.x + top.z, -5) / 18);
            }
            for (int i = 0; i < perimeter.Count; i++)
            {
                int j = (i + 1) % perimeter.Count;
                stoneFaces.Add(perimeter[i]); stoneFaces.Add(perimeter[j]); stoneFaces.Add(skirt + i);
                stoneFaces.Add(perimeter[j]); stoneFaces.Add(skirt + j); stoneFaces.Add(skirt + i);
            }

            terraceMesh = new Mesh { name = "Himalayan mountainside" };
            terraceMesh.SetVertices(vertices);
            terraceMesh.SetUVs(0, uv);
            terraceMesh.subMeshCount = 2;
            terraceMesh.SetTriangles(stoneFaces, 0);
            terraceMesh.SetTriangles(snowFaces, 1);
            terraceMesh.RecalculateNormals();
            terraceMesh.RecalculateTangents();
            var shelf = new GameObject("Himalayan mountainside");
            shelf.transform.SetParent(root.transform, false);
            shelf.AddComponent<MeshFilter>().sharedMesh = terraceMesh;
            shelf.AddComponent<MeshRenderer>().sharedMaterials = new[] { rock, snow };
            var collider = shelf.AddComponent<MeshCollider>();
            collider.sharedMesh = terraceMesh;
            return collider;

            void AddSurfaceTriangle(int a, int b, int c)
            {
                bool aSnow = snowLine[a] > 0;
                bool bSnow = snowLine[b] > 0;
                bool cSnow = snowLine[c] > 0;
                if (aSnow == bSnow && aSnow == cSnow)
                {
                    AddTriangle(aSnow ? snowFaces : stoneFaces, a, b, c);
                    return;
                }

                // Rotate the triangle so A is the only corner on its side of the snow line.
                if (aSnow == bSnow) (a, b, c) = (c, a, b);
                else if (aSnow == cSnow) (a, b, c) = (b, c, a);
                int ab = SnowEdge(a, b), ac = SnowEdge(a, c);
                var small = snowLine[a] > 0 ? snowFaces : stoneFaces;
                var large = snowLine[a] > 0 ? stoneFaces : snowFaces;
                AddTriangle(small, a, ab, ac);
                AddTriangle(large, ab, b, c);
                AddTriangle(large, ab, c, ac);
            }

            int SnowEdge(int a, int b)
            {
                var edge = (Mathf.Min(a, b), Mathf.Max(a, b));
                if (snowEdges.TryGetValue(edge, out int index)) return index;
                float blend = snowLine[a] / (snowLine[a] - snowLine[b]);
                index = vertices.Count;
                vertices.Add(Vector3.Lerp(vertices[a], vertices[b], blend));
                uv.Add(Vector2.Lerp(uv[a], uv[b], blend));
                snowEdges.Add(edge, index);
                return index;
            }

            static void AddTriangle(List<int> faces, int a, int b, int c)
            {
                faces.Add(a);
                faces.Add(b);
                faces.Add(c);
            }
        }

        private void Rock(string name, Mesh mesh, Vector3 position, Vector3 size, Material material,
            Quaternion rotation, bool solid = false)
        {
            var piece = new GameObject(name);
            piece.transform.SetParent(root.transform, false);
            piece.transform.localScale = new Vector3(size.x / mesh.bounds.size.x, size.y / mesh.bounds.size.y,
                size.z / mesh.bounds.size.z);
            piece.transform.localRotation = rotation;
            piece.transform.localPosition = position - rotation * Vector3.Scale(mesh.bounds.center, piece.transform.localScale);
            piece.AddComponent<MeshFilter>().sharedMesh = mesh;
            piece.AddComponent<MeshRenderer>().sharedMaterial = material;
            if (solid) piece.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        private void Block(string name, Vector3 position, Vector3 size, Material material,
            Quaternion rotation = default)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.transform.SetParent(root.transform, false);
            block.transform.localPosition = position;
            block.transform.localRotation = rotation == default ? Quaternion.identity : rotation;
            block.transform.localScale = size;
            block.GetComponent<Renderer>().sharedMaterial = material;
        }

        private void Lamp(Vector3 position, Color color, float range)
        {
            var lamp = new GameObject("Cavern light");
            lamp.transform.SetParent(root.transform, false);
            lamp.transform.localPosition = position;
            var light = lamp.AddComponent<Light>();
            light.type = LightType.Point;
#if UNITY_EDITOR
            light.lightmapBakeType = LightmapBakeType.Baked;
#endif
            if (Application.isPlaying) light.enabled = false;
            light.color = color;
            light.range = range;
            light.intensity = 18;
        }
    }
}
