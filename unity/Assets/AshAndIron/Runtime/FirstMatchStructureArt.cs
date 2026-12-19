using UnityEngine;

namespace AshAndIron.Game
{
    internal static class FirstMatchStructureArt
    {
        const int ContactSize = 32;
        static Sprite contact;

        public static void AddContact(Transform parent, Vector3 position, float width, float depth)
        {
            var shadow = new GameObject("structure contact shadow");
            shadow.transform.SetParent(parent, false);
            shadow.transform.localPosition = position;
            shadow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            shadow.transform.localScale = new Vector3(width, depth, 1f);
            var view = shadow.AddComponent<SpriteRenderer>();
            view.sprite = Contact();
            view.sortingOrder = 2;
        }

        static Sprite Contact()
        {
            if (contact != null) return contact;

            var texture = new Texture2D(ContactSize, ContactSize, TextureFormat.RGBA32, false)
            {
                name = "Structure contact falloff",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            var pixels = new Color32[ContactSize * ContactSize];
            for (int y = 0; y < ContactSize; y++)
            for (int x = 0; x < ContactSize; x++)
            {
                float u = (x + .5f) * 2f / ContactSize - 1f;
                float v = (y + .5f) * 2f / ContactSize - 1f;
                float weight = Mathf.Clamp01(1f - u * u - v * v);
                pixels[y * ContactSize + x] = new Color32(17, 26, 17, (byte)(132f * weight * weight));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            contact = Sprite.Create(texture, new Rect(0, 0, ContactSize, ContactSize),
                new Vector2(.5f, .5f), ContactSize);
            return contact;
        }
    }
}
