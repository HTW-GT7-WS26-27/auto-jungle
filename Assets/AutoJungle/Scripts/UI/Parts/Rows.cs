using UnityEngine;

namespace AutoJungle
{
    /// <summary>Fills a container with rows. The first child in the scene or prefab is the template for any extra rows.</summary>
    public static class Rows
    {
        /// <summary>Returns <paramref name="count"/> active rows, adding copies if needed and hiding the rest.</summary>
        public static T[] Fill<T>(Transform box, int count) where T : Component
        {
            while (box.childCount < count) Object.Instantiate(box.GetChild(0), box);
            var rows = new T[count];
            for (int i = 0; i < box.childCount; i++)
            {
                var row = box.GetChild(i); row.gameObject.SetActive(i < count);
                if (i < count) rows[i] = row.GetComponent<T>();
            }
            return rows;
        }
    }
}
