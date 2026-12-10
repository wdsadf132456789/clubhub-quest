using UnityEngine;

namespace ClubHub
{
    public sealed class ClubHubInteractable : MonoBehaviour
    {
        public enum Action { Door, Furniture, Board, Drawer }
        [SerializeField] Action action;
        [SerializeField] string destination;
        [SerializeField] string prompt;
        [SerializeField] Renderer furniture;
        [SerializeField] Material[] finishes;
        [SerializeField] string preferenceKey;
        int finishIndex;
        TextMesh boardText;
        int markerStrokes;
        const int StrokeLimit = 64;
        const int PointsPerStroke = 256;

        internal bool IsWhiteboard => action == Action.Board;

        internal LineRenderer DrawMarker(LineRenderer stroke, RaycastHit hit)
        {
            Vector3 point = hit.point + hit.normal * .012f;
            if (stroke && stroke.positionCount < PointsPerStroke)
            {
                if ((stroke.GetPosition(stroke.positionCount - 1) - point).sqrMagnitude >= .0001f)
                {
                    stroke.positionCount++;
                    stroke.SetPosition(stroke.positionCount - 1, point);
                }
                return stroke;
            }

            var ink = Resources.Load<Material>("ClubHubMirror");
            if (!ink) return null;
            Vector3 start = stroke ? stroke.GetPosition(stroke.positionCount - 1) : point;
            if (markerStrokes == StrokeLimit)
            {
                var oldest = transform.Find("Marker stroke 0");
                if (oldest) Destroy(oldest.gameObject);
                for (int i = 1; i < StrokeLimit; i++)
                {
                    var previous = transform.Find("Marker stroke " + i);
                    if (previous) previous.name = "Marker stroke " + (i - 1);
                }
                markerStrokes--;
            }

            var mark = new GameObject("Marker stroke " + markerStrokes++);
            mark.transform.SetParent(transform, true);
            stroke = mark.AddComponent<LineRenderer>();
            stroke.sharedMaterial = ink;
            stroke.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            stroke.receiveShadows = false;
            stroke.widthMultiplier = .018f;
            stroke.numCapVertices = 3;
            stroke.positionCount = 2;
            stroke.SetPosition(0, start);
            stroke.SetPosition(1, point);
            return stroke;
        }

        Vector3 drawerHome;
        Rigidbody drawerBody;
        float drawerTravel, drawerTarget;
        internal float DrawerOpening => drawerTravel;
        internal Vector3 DrawerDropPoint => transform.TransformPoint(new Vector3(0, .17f, .20f));
        internal bool IsDrawer => action == Action.Drawer;

        internal static void AddDrawer(Transform wardrobe)
        {
            if (!wardrobe || wardrobe.Find("Sliding drawer")) return;
            var cabinet = wardrobe.GetComponent<Renderer>();
            var material = cabinet.sharedMaterial;
            cabinet.enabled = false;
            foreach (var collider in wardrobe.GetComponents<Collider>()) collider.enabled = false;

            Box(wardrobe, "Cabinet top", new Vector3(0, .47f, 0), new Vector3(1,.06f,1), material);
            Box(wardrobe, "Cabinet back", new Vector3(0, 0, .46f), new Vector3(1,1,.08f), material);
            foreach (var side in new[] { -.46f, .46f })
                Box(wardrobe, "Cabinet side", new Vector3(side,0,0), new Vector3(.08f,1,1), material);
            Box(wardrobe, "Cupboard", new Vector3(0,-.17f,0), new Vector3(.84f,.66f,.84f), material);

            var drawer = new GameObject("Sliding drawer");
            drawer.transform.SetParent(wardrobe, false);
            drawer.transform.localPosition = new Vector3(0,.22f,-.5f);
            var trim = Resources.Load<Material>("ClubHubAvatar");
            Box(drawer.transform, "Drawer front", Vector3.zero, new Vector3(.88f,.115f,.07f), trim);
            Box(drawer.transform, "Drawer pull", new Vector3(0,0,-.06f), new Vector3(.25f,.025f,.055f), material);
            Box(drawer.transform, "Tray floor", new Vector3(0,-.045f,.27f), new Vector3(.82f,.025f,.56f), material);
            foreach (var side in new[] { -.39f, .39f })
                Box(drawer.transform, "Tray side", new Vector3(side,0,.27f), new Vector3(.04f,.10f,.56f), material);
            Box(drawer.transform, "Tray back", new Vector3(0,0,.55f), new Vector3(.82f,.10f,.04f), material);
            var body = drawer.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            var interaction = drawer.AddComponent<ClubHubInteractable>();
            interaction.action = Action.Drawer;
            interaction.prompt = "Drawer";
            interaction.drawerBody = body;
            interaction.drawerHome = drawer.transform.localPosition;
        }

        static void Box(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.localPosition = position;
            box.transform.localScale = size;
            if (material) box.GetComponent<Renderer>().sharedMaterial = material;
        }

        internal void SetDrawerTravel(float travel) => drawerTarget = Mathf.Clamp01(travel);

        void FixedUpdate()
        {
            if (!drawerBody || Mathf.Approximately(drawerTravel, drawerTarget)) return;
            drawerTravel = Mathf.MoveTowards(drawerTravel, drawerTarget, Time.fixedDeltaTime * 1.4f);
            drawerBody.MovePosition(transform.parent.TransformPoint(drawerHome + Vector3.back * (.66f * drawerTravel)));
        }

        public string Prompt => prompt;

        void Start()
        {
            if (action == Action.Board)
            {
                var surface = new GameObject("Whiteboard notes");
                surface.transform.SetPositionAndRotation(transform.TransformPoint(new Vector3(0, -.12f, -.53f)), transform.rotation);
                surface.transform.SetParent(transform, true);
                boardText = ClubHubSign.AddText(surface, .026f);
                RefreshBoard();
            }

            if (action == Action.Furniture && furniture && finishes.Length > 0)
            {
                finishIndex = Mathf.Clamp(PlayerPrefs.GetInt(preferenceKey), 0, finishes.Length - 1);
                furniture.sharedMaterial = finishes[finishIndex];
            }
        }

        public void RefreshBoard()
        {
            if (!boardText) return;
            var text = PlayerPrefs.GetString("ClubHub.Board." + preferenceKey).Replace("\r", "").Replace("\n", " ");
            int count = Mathf.Min(text.Length, 120);
            if (count == 0)
            {
                boardText.text = "";
                return;
            }
            var lines = new System.Text.StringBuilder();
            for (int index = 0; index < count; index += 30)
            {
                if (index > 0) lines.AppendLine();
                lines.Append(text, index, Mathf.Min(30, count - index));
            }
            Vector3 size = transform.lossyScale;
            ClubHubSign.SetFittedText(boardText, lines.ToString(), .026f, size.x * .82f, size.y * .57f);
        }

        public void Use(ClubHubPlayer player)
        {
            switch (action)
            {
                case Action.Door:
                    player.Travel(destination);
                    break;
                case Action.Furniture when furniture && finishes.Length > 0:
                    finishIndex = (finishIndex + 1) % finishes.Length;
                    furniture.sharedMaterial = finishes[finishIndex];
                    PlayerPrefs.SetInt(preferenceKey, finishIndex);
                    PlayerPrefs.Save();
                    break;
                case Action.Drawer:
                    SetDrawerTravel(drawerTarget >= .5f ? 0f : 1f);
                    break;
                case Action.Board:
                    player.OpenBoard(preferenceKey, this);
                    break;
            }
        }
    }
}
