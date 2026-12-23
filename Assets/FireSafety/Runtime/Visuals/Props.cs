using UnityEngine;

namespace FireSafety
{
    /// <summary>Primitive helpers: no colliders unless asked, no shadows.</summary>
    public static class Shapes
    {
        public static void StripCollider(GameObject go)
        {
            var c = go.GetComponent<Collider>();
            if (c == null) return;
            if (Application.isPlaying) Object.Destroy(c);
            else Object.DestroyImmediate(c);
        }

        public static void SetMaterial(GameObject go, Material m)
        {
            var r = go.GetComponent<Renderer>();
            if (r == null) return;
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        public static GameObject Box(Transform parent, string name, Vector3 localPos, Vector3 size, Material m)
        {
            return Primitive(PrimitiveType.Cube, parent, name, localPos, Quaternion.identity, size, m);
        }

        public static GameObject Primitive(PrimitiveType type, Transform parent, string name, Vector3 localPos, Quaternion localRot, Vector3 scale, Material m)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            StripCollider(go);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = scale;
            SetMaterial(go, m);
            return go;
        }

        /// <summary>A flat quad lying on the floor (facing up), unit size: scale x/y to set the diameter.</summary>
        public static GameObject FloorDisc(Transform parent, string name, Material m, float lift)
        {
            return Primitive(PrimitiveType.Quad, parent, name, new Vector3(0f, lift, 0f), Quaternion.Euler(90f, 0f, 0f), Vector3.one, m);
        }

        public static TextMesh Label(Transform parent, string text, Vector3 localPos, Quaternion localRot, float charSize, Color color, Font font)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.fontSize = 64;
            tm.characterSize = charSize;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            if (font != null)
            {
                tm.font = font;
                go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            }
            return tm;
        }

        /// <summary>Box collider around all renderers below root (for tap-to-interact objects).</summary>
        public static BoxCollider FitCollider(GameObject root, float padding)
        {
            var renderers = root.GetComponentsInChildren<Renderer>();
            var col = root.GetComponent<BoxCollider>();
            if (col == null) col = root.AddComponent<BoxCollider>();
            if (renderers.Length == 0)
            {
                col.center = new Vector3(0f, 0.3f, 0f);
                col.size = new Vector3(0.4f, 0.6f, 0.4f);
                return col;
            }
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            Vector3 c = root.transform.InverseTransformPoint(b.center);
            Vector3 s = root.transform.InverseTransformVector(b.size);
            col.center = c;
            col.size = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z)) + Vector3.one * padding;
            return col;
        }
    }

    /// <summary>Classroom props built from simple parts (desk with chair, backpack, doors, extinguisher, markers).</summary>
    public static class Props
    {
        public static GameObject DeskWithChair(Transform parent, string name, Vector3 pos, Quaternion rot, DrillVisualKit kit)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(pos, rot);
            Material wood = kit.Opaque(kit.woodMaterial, new Color(0.62f, 0.45f, 0.28f));
            Material metal = kit.Opaque(kit.metalMaterial, new Color(0.35f, 0.37f, 0.4f));

            // Desk: 1.0 x 0.5 m top at 0.75 m, steel legs, front modesty panel.
            Shapes.Box(root.transform, "Top", new Vector3(0f, 0.74f, 0f), new Vector3(1.0f, 0.035f, 0.5f), wood);
            Shapes.Box(root.transform, "Panel", new Vector3(0f, 0.5f, 0.22f), new Vector3(0.96f, 0.4f, 0.02f), wood);
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -1f : 1f) * 0.46f;
                float z = (i < 2 ? -1f : 1f) * 0.21f;
                Shapes.Box(root.transform, "Leg" + i, new Vector3(x, 0.36f, z), new Vector3(0.035f, 0.72f, 0.035f), metal);
            }

            // Chair behind the desk (towards the start point).
            var chair = new GameObject("Chair").transform;
            chair.SetParent(root.transform, false);
            chair.localPosition = new Vector3(0f, 0f, -0.55f);
            Shapes.Box(chair, "Seat", new Vector3(0f, 0.45f, 0f), new Vector3(0.42f, 0.03f, 0.4f), wood);
            Shapes.Box(chair, "Back", new Vector3(0f, 0.72f, -0.19f), new Vector3(0.42f, 0.32f, 0.025f), wood);
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -1f : 1f) * 0.18f;
                float z = (i < 2 ? -1f : 1f) * 0.17f;
                float h = i < 2 ? 0.86f : 0.44f;
                Shapes.Box(chair, "Leg" + i, new Vector3(x, h * 0.5f, z), new Vector3(0.025f, h, 0.025f), metal);
            }
            return root;
        }

        /// <summary>School backpack with a collider so it can be tapped (picking it up is a wrong decision).</summary>
        public static GameObject Backpack(Transform parent, string name, Vector3 pos, Quaternion rot, DrillVisualKit kit)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(pos, rot);
            Material fabric = kit.Opaque(kit.fabricMaterial, new Color(0.12f, 0.35f, 0.75f));
            Material dark = kit.Opaque(kit.metalMaterial, new Color(0.15f, 0.15f, 0.18f));

            Shapes.Box(root.transform, "Body", new Vector3(0f, 0.2f, 0f), new Vector3(0.32f, 0.4f, 0.17f), fabric);
            Shapes.Primitive(PrimitiveType.Capsule, root.transform, "Top", new Vector3(0f, 0.4f, 0f), Quaternion.Euler(0f, 0f, 90f), new Vector3(0.17f, 0.16f, 0.17f), fabric);
            Shapes.Box(root.transform, "Pocket", new Vector3(0f, 0.13f, -0.1f), new Vector3(0.24f, 0.16f, 0.05f), fabric);
            Shapes.Box(root.transform, "Zip", new Vector3(0f, 0.21f, -0.126f), new Vector3(0.2f, 0.012f, 0.005f), dark);
            Shapes.Box(root.transform, "StrapL", new Vector3(-0.08f, 0.22f, 0.095f), new Vector3(0.04f, 0.36f, 0.015f), dark);
            Shapes.Box(root.transform, "StrapR", new Vector3(0.08f, 0.22f, 0.095f), new Vector3(0.04f, 0.36f, 0.015f), dark);
            Shapes.Primitive(PrimitiveType.Cylinder, root.transform, "Handle", new Vector3(0f, 0.5f, 0f), Quaternion.Euler(0f, 0f, 90f), new Vector3(0.02f, 0.05f, 0.02f), dark);

            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.25f, 0f);
            col.size = new Vector3(0.5f, 0.6f, 0.4f);
            return root;
        }

        /// <summary>Door A on the left wall, blocked by fire. Its +Z faces into the room.</summary>
        public static GameObject DoorA(Transform parent, Vector3 pos, Quaternion rot, DrillVisualKit kit)
        {
            var root = new GameObject("DoorA");
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(pos, rot);
            Material frame = kit.Opaque(kit.metalMaterial, new Color(0.3f, 0.3f, 0.32f));
            Material door = kit.Opaque(kit.doorMaterial, new Color(0.45f, 0.28f, 0.16f));

            Shapes.Box(root.transform, "PostL", new Vector3(-0.5f, 1.05f, 0f), new Vector3(0.08f, 2.1f, 0.12f), frame);
            Shapes.Box(root.transform, "PostR", new Vector3(0.5f, 1.05f, 0f), new Vector3(0.08f, 2.1f, 0.12f), frame);
            Shapes.Box(root.transform, "Header", new Vector3(0f, 2.12f, 0f), new Vector3(1.08f, 0.1f, 0.12f), frame);
            var leaf = new GameObject("Leaf").transform;
            leaf.SetParent(root.transform, false);
            leaf.localPosition = new Vector3(-0.46f, 0f, 0f);
            leaf.localRotation = Quaternion.Euler(0f, -25f, 0f);
            Shapes.Box(leaf, "Panel", new Vector3(0.46f, 1.03f, 0f), new Vector3(0.9f, 2.04f, 0.045f), door);
            Shapes.Box(leaf, "Handle", new Vector3(0.82f, 1.0f, 0.04f), new Vector3(0.1f, 0.025f, 0.025f), frame);
            Shapes.Label(root.transform, VN.DoorALabel, new Vector3(0f, 2.35f, 0.07f), Quaternion.Euler(0f, 180f, 0f), 0.025f, new Color(1f, 0.6f, 0.4f), kit.Font);
            return root;
        }

        /// <summary>Door B (the clear exit) with the project's EXIT sign mounted on the header. Its +Z points out of the room.</summary>
        public static GameObject DoorB(Transform parent, Vector3 pos, Quaternion rot, DrillVisualKit kit)
        {
            var root = new GameObject("DoorB");
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(pos, rot);
            Material frame = kit.Opaque(kit.exitGreenMaterial, new Color(0.1f, 0.7f, 0.3f));

            Shapes.Box(root.transform, "PostL", new Vector3(-0.55f, 1.05f, 0f), new Vector3(0.09f, 2.1f, 0.12f), frame);
            Shapes.Box(root.transform, "PostR", new Vector3(0.55f, 1.05f, 0f), new Vector3(0.09f, 2.1f, 0.12f), frame);
            Shapes.Box(root.transform, "Header", new Vector3(0f, 2.12f, 0f), new Vector3(1.19f, 0.1f, 0.12f), frame);

            if (kit.exitSignPrefab != null)
            {
                // Prefab_ExitSign holds its sign about 1.6 m above its pivot; lift it to just above the header.
                var sign = Object.Instantiate(kit.exitSignPrefab, root.transform);
                sign.name = "ExitSign";
                sign.transform.localPosition = new Vector3(0f, 0.66f, -0.08f);
                sign.transform.localRotation = Quaternion.identity;
            }
            else
            {
                Shapes.Box(root.transform, "SignBoard", new Vector3(0f, 2.4f, -0.02f), new Vector3(0.6f, 0.22f, 0.03f), frame);
                Shapes.Label(root.transform, "EXIT", new Vector3(0f, 2.4f, -0.04f), Quaternion.identity, 0.03f, Color.white, kit.Font);
            }
            Shapes.Label(root.transform, VN.DoorBLabel, new Vector3(0f, 1.95f, -0.08f), Quaternion.identity, 0.02f, new Color(0.7f, 1f, 0.75f), kit.Font);
            return root;
        }

        /// <summary>The project's EXIT sign above a real door. <paramref name="inward"/> points from the door into the room, which the sign faces.</summary>
        public static GameObject ExitSign(Transform parent, Vector3 door, Vector3 inward, DrillVisualKit kit)
        {
            Quaternion facingDoor = Quaternion.LookRotation(-inward, Vector3.up);
            GameObject sign;
            if (kit.exitSignPrefab != null)
            {
                // Same mounting as in the other scenarios: the prefab holds its sign about 1.6 m above its pivot.
                sign = Object.Instantiate(kit.exitSignPrefab, parent);
                sign.transform.SetPositionAndRotation(door + Vector3.up * 0.62f + inward * 0.08f, facingDoor);
            }
            else
            {
                sign = new GameObject();
                sign.transform.SetParent(parent, false);
                sign.transform.SetPositionAndRotation(door + inward * 0.06f, facingDoor);
                Shapes.Box(sign.transform, "SignBoard", new Vector3(0f, 2.25f, 0f), new Vector3(0.6f, 0.22f, 0.03f), kit.Opaque(kit.exitGreenMaterial, new Color(0.1f, 0.7f, 0.3f)));
                Shapes.Label(sign.transform, "EXIT", new Vector3(0f, 2.25f, -0.02f), Quaternion.identity, 0.03f, Color.white, kit.Font);
            }
            sign.name = "ExitSign";
            return sign;
        }

        public static GameObject Extinguisher(Transform parent, Vector3 pos, Quaternion rot, DrillVisualKit kit)
        {
            GameObject root;
            if (kit.extinguisherPrefab != null)
            {
                root = Object.Instantiate(kit.extinguisherPrefab, pos, rot, parent);
                root.name = "Extinguisher";
            }
            else
            {
                root = new GameObject("Extinguisher");
                root.transform.SetParent(parent, false);
                root.transform.SetPositionAndRotation(pos, rot);
                Material red = MaterialUtil.CreateLit(new Color(0.8f, 0.08f, 0.08f));
                Shapes.Primitive(PrimitiveType.Cylinder, root.transform, "Body", new Vector3(0f, 0.3f, 0f), Quaternion.identity, new Vector3(0.16f, 0.3f, 0.16f), red);
            }
            Shapes.FitCollider(root, 0.15f);
            return root;
        }

        public static GameObject Marker(Transform parent, string name, Vector3 pos, Color color, DrillVisualKit kit)
        {
            Material m = kit.markerMaterial != null ? new Material(kit.markerMaterial) : MaterialUtil.CreateLit(color);
            MaterialUtil.SetColor(m, color);
            var go = Shapes.Primitive(PrimitiveType.Cylinder, parent, name, Vector3.zero, Quaternion.identity, new Vector3(0.22f, 0.012f, 0.22f), m);
            go.transform.position = pos + Vector3.up * 0.012f;
            return go;
        }
    }
}
