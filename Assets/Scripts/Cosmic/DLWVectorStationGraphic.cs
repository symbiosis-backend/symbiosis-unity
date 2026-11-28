using UnityEngine;
using UnityEngine.UI;

using UnityEngine.Rendering;

using UnityEngine.U2D;
using Unity.Collections;
using Unity.Profiling;

namespace MahjongGame.Cosmic
{
    /// <summary>Raster-atlas art layers with preserved source identity and legacy SVG fallback.</summary>
    [AddComponentMenu("Dynasty Legacy/Vector Station Graphic")]
    
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class DLWVectorStationGraphic : MaskableGraphic
    {
        private static readonly ProfilerMarker RebuildMarker = new ProfilerMarker("DLW.VectorMesh.Rebuild");

        // Adapted from Unity SVGImage.cs, com.unity.vectorgraphics2.0.0-preview.21.
        // Unity Companion License: Assets/ThirdParty/UnityVectorGraphicsUI/LICENSE.md.
        protected override void OnEnable()
        {
            DLWRasterLayerLibrary.TryResolve(m_Sprite, out rasterLayer, out rasterTexture);
            base.OnEnable();
            EnableGradientChannel();
        }

        protected override void OnCanvasHierarchyChanged()
        {
            base.OnCanvasHierarchyChanged();
            EnableGradientChannel();
        }

        private void EnableGradientChannel()
        {
            Canvas current = canvas;
            if (current == null) return;
            current.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord2;
            if (current.rootCanvas != null)
                current.rootCanvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord2;
        }

        [SerializeField] private Sprite m_Sprite = null;
        private DLWRasterLayerLibrary.Layer rasterLayer;
        private Texture2D rasterTexture;

        // Animation code keeps the same source Sprite and transforms; raster layers use UI/Default.
        public override Material material
        {
            get => rasterLayer != null ? defaultMaterial : base.material;
            set => base.material = value;
        }

        [SerializeField] private bool m_PreserveAspect = false;

        /// <summary>If true, preserves the aspect ratio of the SVG image.</summary>
        public bool preserveAspect {
            get { return m_PreserveAspect; }
            set {
                if (m_PreserveAspect != value) {
                    m_PreserveAspect = value;
                    SetVerticesDirty();
                }
            }
        }

        /// <summary>
        /// The sprite that is used to render this image.
        /// </summary>
        /// <remarks>
        /// This returns the source Sprite of an Image. This Sprite can also be viewed and changed in the Inspector as part of an Image component. This can also be used to change the Sprite using a script.
        /// </remarks>
        public Sprite sprite
        {
            get { return m_Sprite; }
            set
            {
                if (m_Sprite !=  value)
                {
                    m_Sprite = value;
                    DLWRasterLayerLibrary.TryResolve(value, out rasterLayer, out rasterTexture);
                    SetAllDirty();
                }
            }
        }

        /// <summary>
        /// The main texture of the SVG image.  This will be a white texture for textureless images.
        /// </summary>
        public override Texture mainTexture
        {
            get
            {
                if (rasterLayer != null) return rasterTexture != null ? rasterTexture : s_WhiteTexture;
                if (sprite == null)
                {
                    if (material != null && material.mainTexture != null)
                    {
                        return material.mainTexture;
                    }
                    return s_WhiteTexture;
                }

                return sprite.texture != null ? sprite.texture : s_WhiteTexture;
            }
        }

        /// <summary>Populates the mesh</summary>
        /// <param name="toFill">The vertices to fill</param>
        protected override void OnPopulateMesh(VertexHelper toFill)
        {
            if (rasterLayer != null)
            {
                GenerateRasterQuad(toFill);
                return;
            }
            if (sprite == null)
            {
                base.OnPopulateMesh(toFill);
                return;
            }

            using (RebuildMarker.Auto()) GenerateSprite(toFill);
        }

        private void GenerateRasterQuad(VertexHelper mesh)
        {
            mesh.Clear();
            if (rasterLayer.empty) return;
            Vector2 size = GetDrawingDimensions(m_PreserveAspect);
            Vector2 pivot = rectTransform.pivot;
            float left = (rasterLayer.cropX - pivot.x) * size.x;
            float bottom = (rasterLayer.cropY - pivot.y) * size.y;
            float right = left + rasterLayer.cropWidth * size.x;
            float top = bottom + rasterLayer.cropHeight * size.y;
            float u = rasterLayer.uvX, v = rasterLayer.uvY;
            float uMax = u + rasterLayer.uvWidth, vMax = v + rasterLayer.uvHeight;
            mesh.AddVert(new Vector3(left, bottom), color, new Vector2(u, v));
            mesh.AddVert(new Vector3(left, top), color, new Vector2(u, vMax));
            mesh.AddVert(new Vector3(right, top), color, new Vector2(uMax, vMax));
            mesh.AddVert(new Vector3(right, bottom), color, new Vector2(uMax, v));
            mesh.AddTriangle(0, 1, 2);
            mesh.AddTriangle(2, 3, 0);
        }

        void GenerateSprite(VertexHelper vh)
        {
            var spriteSize = new Vector2(sprite.rect.width, sprite.rect.height);

            // Covert sprite pivot into normalized space.
            var spritePivot = sprite.pivot / spriteSize;
            var rectPivot = rectTransform.pivot;
            var drawingSize = GetDrawingDimensions(m_PreserveAspect);
            // All layers share the preserved SVG viewport, independent of painted bounds.
            var spriteBoundSize = spriteSize / sprite.pixelsPerUnit;

            // Calculate the drawing offset based on the difference between the two pivots.
            var drawOffset = (rectPivot - spritePivot) * drawingSize;

            // Borrow Sprite-owned buffers only for this synchronous rebuild. Do not
            // dispose or retain these views across reimports/geometry changes.
            var vertices = sprite.GetVertexAttribute<Vector3>(VertexAttribute.Position);
            var uvs = sprite.GetVertexAttribute<Vector2>(VertexAttribute.TexCoord0);
            var triangles = sprite.GetIndices();
            bool hasColorAttribute = sprite.HasVertexAttribute(VertexAttribute.Color);
            var spriteColors = hasColorAttribute
                ? sprite.GetVertexAttribute<Color32>(VertexAttribute.Color)
                : default(NativeSlice<Color32>);
            bool hasTextCord2Attribute = sprite.HasVertexAttribute(VertexAttribute.TexCoord2);
            var textureCoordinates2 = hasTextCord2Attribute
                ? sprite.GetVertexAttribute<Vector2>(VertexAttribute.TexCoord2)
                : default(NativeSlice<Vector2>);

            var tint = color;
            vh.Clear();
            for (int i = 0; i < vertices.Length; ++i)
            {
                UIVertex vertex = UIVertex.simpleVert;
                vertex.position = new Vector3(
                    (vertices[i].x / spriteBoundSize.x) * drawingSize.x - drawOffset.x,
                    (vertices[i].y / spriteBoundSize.y) * drawingSize.y - drawOffset.y);
                vertex.color = hasColorAttribute ? tint * spriteColors[i] : tint;
                vertex.uv0 = uvs[i];
                if (hasTextCord2Attribute) vertex.uv2 = textureCoordinates2[i];
                vh.AddVert(vertex);
            }
            for (int i = 0; i < triangles.Length; i += 3)
                vh.AddTriangle(triangles[i], triangles[i + 1], triangles[i + 2]);
        }

        private Vector2 GetDrawingDimensions(bool shouldPreserveAspect)
        {
            var size = new Vector2(sprite.rect.width, sprite.rect.height);

            Rect r = GetPixelAdjustedRect();

            if (shouldPreserveAspect && size.sqrMagnitude > 0.0f)
            {
                var spriteRatio = size.x / size.y;
                var rectRatio = r.width / r.height;

                if (spriteRatio > rectRatio)
                    r.height = r.width * (1.0f / spriteRatio);
                else
                    r.width = r.height * spriteRatio;
            }

            return r.size;
        }
    }
}
