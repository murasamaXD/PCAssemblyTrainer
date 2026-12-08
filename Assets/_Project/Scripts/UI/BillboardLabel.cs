using UnityEngine;

namespace PCTrainer
{
    /// <summary>Статичний 3D-напис (TextMesh), що завжди повернутий обличчям до гравця — для підказок у сцені.</summary>
    [RequireComponent(typeof(TextMesh))]
    public class BillboardLabel : MonoBehaviour
    {
        [SerializeField, TextArea] string message = "";
        [SerializeField] float characterSize = 0.01f;
        [SerializeField] int fontSize = 64;

        public void Configure(string text, float size = 0.01f)
        {
            message = text;
            characterSize = size;
        }

        void Awake()
        {
            var tm = GetComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.font = font;
            tm.text = message;
            tm.fontSize = fontSize;
            tm.characterSize = characterSize;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = new Color(1f, 0.95f, 0.6f);
            var meshRenderer = GetComponent<MeshRenderer>();
            if (font != null && meshRenderer != null) meshRenderer.sharedMaterial = font.material;
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 away = transform.position - cam.transform.position;
            away.y = 0f;
            if (away.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.LookRotation(away);
        }
    }
}
