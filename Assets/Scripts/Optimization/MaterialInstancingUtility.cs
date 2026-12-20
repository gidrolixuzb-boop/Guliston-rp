using System;
using System.Reflection;
using UnityEngine;

namespace Guliston.Optimization
{
    /// <summary>
    /// GPU Instancing ni yoqish uchun yordamchi (6-bosqich).
    /// Unity'da Material.enableInstancing xususiyati mavjud; stub muhitida xavfsiz aylanadi.
    /// </summary>
    public static class MaterialInstancingUtility
    {
        public static void EnableInstancing(Material material)
        {
            if (material == null)
            {
                return;
            }

            TrySetBool(material, "enableInstancing", true);
        }

        public static void EnableInstancing(Component renderer)
        {
            if (renderer == null)
            {
                return;
            }

            try
            {
                PropertyInfo materialProperty = renderer.GetType().GetProperty("sharedMaterial");
                if (materialProperty != null)
                {
                    Material material = materialProperty.GetValue(renderer) as Material;
                    EnableInstancing(material);
                }
            }
            catch (Exception)
            {
                // Stub muhitida xususiyat bo'lmasa, jim o'tamiz.
            }
        }

        public static void EnableInstancingForHierarchy(GameObject root)
        {
            if (root == null)
            {
                return;
            }

            try
            {
                MethodInfo method = root.GetType().GetMethod("GetComponentsInChildren", new Type[] { typeof(bool) });
                if (method != null)
                {
                    MethodInfo generic = method.MakeGenericMethod(typeof(Component));
                    Component[] renderers = generic.Invoke(root, new object[] { true }) as Component[];
                    if (renderers != null)
                    {
                        for (int i = 0; i < renderers.Length; i++)
                        {
                            if (renderers[i] != null && renderers[i].GetType().Name.IndexOf("Renderer", StringComparison.Ordinal) >= 0)
                            {
                                EnableInstancing(renderers[i]);
                            }
                        }
                    }
                }
            }
            catch (Exception)
            {
                // Stub muhitida metod bo'lmasa, jim o'tamiz.
            }
        }

        private static void TrySetBool(object target, string propertyName, bool value)
        {
            if (target == null)
            {
                return;
            }

            try
            {
                PropertyInfo property = target.GetType().GetProperty(propertyName);
                if (property != null && property.CanWrite)
                {
                    property.SetValue(target, value);
                }
            }
            catch (Exception)
            {
                // Stub muhitida yoki xususiyat bo'lmasa, jim o'tamiz.
            }
        }
    }
}