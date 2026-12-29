#region Header

/*

Copyright(c) 2026 andyhebear.see https://github.com/andyhebear/Ogre.CsharpComponents
Original file header:

This file is part of Caelum.
See http://www.ogre3d.org/wiki/index.php/Caelum


 */

#endregion Header


namespace ogre.CaelumSharp
{
    using System;

    using Math = System.Math;

    using Mogre;

    public class InternalUtilities
    {
        #region Enumerations

        public enum DomeType
        {
            Gradients,
            Starfield
        }

        #endregion Enumerations

        #region Methods

        #region Public Static Methods

        public static CompositorPtr CheckCompositorSupported(string name)
        {
            CompositorPtr comp = CompositorManager.Singleton.GetByName(name);
            if (comp == null)
            {
                throw new Exception("Can't find compositor \"" + name + "\"");
            }

            // Check the compositor is supported after loading.
            comp.Load();
            if (comp.NumSupportedTechniques == 0)
            {
                throw new Exception("Can't load compositor \"" + name + "\"");
            }

            return comp;
        }

        public static unsafe void GenerateSphericDome(string name, int segments, DomeType type)
        {
            // Return now if already exists
            if (MeshManager.Singleton.ResourceExists(name))
            {
                return;
            }

            LogManager.Singleton.LogMessage("Caelum: Creating " + name + " sphere mesh resource...");

            // Use the mesh manager to create the mesh
            Mesh msh = MeshManager.Singleton.CreateManual(name, CaelumSystem.ResourceGroupName);

            // Create a submesh
            SubMesh sub = msh.CreateSubMesh();

            // Create the shared vertex data
            VertexData vertexData = new VertexData();
            msh.sharedVertexData = vertexData;

            // Define the vertices' format
            VertexDeclaration vertexDecl = vertexData.vertexDeclaration;
            uint currOffset = 0;

            // Position
            vertexDecl.AddElement(0, currOffset, VertexElementType.VET_FLOAT3, VertexElementSemantic.VES_POSITION);
            currOffset += VertexElement.GetTypeSize(VertexElementType.VET_FLOAT3);

            // Normal
            vertexDecl.AddElement(0, currOffset, VertexElementType.VET_FLOAT3, VertexElementSemantic.VES_NORMAL);
            currOffset += VertexElement.GetTypeSize(VertexElementType.VET_FLOAT3);

            // Texture coordinates
            vertexDecl.AddElement(0, currOffset, VertexElementType.VET_FLOAT2, VertexElementSemantic.VES_TEXTURE_COORDINATES, 0);
            currOffset += VertexElement.GetTypeSize(VertexElementType.VET_FLOAT2);

            // Allocate the vertex buffer
            switch (type)
            {
                case DomeType.Gradients:
                    vertexData.vertexCount = (uint)((segments * (segments - 1)) + 2);
                    break;
                case DomeType.Starfield:
                    vertexData.vertexCount = (uint)((segments + 1) * (segments + 1));
                    break;
            }

            HardwareVertexBufferSharedPtr vbuf = HardwareBufferManager.Singleton.CreateVertexBuffer(vertexDecl.GetVertexSize(0), vertexData.vertexCount, HardwareVertexBuffer.Usage.HBU_STATIC_WRITE_ONLY, false);
            VertexBufferBinding binding = vertexData.vertexBufferBinding;
            binding.SetBinding(0, vbuf);

            float* vertex = (float*)vbuf.Lock(HardwareVertexBuffer.LockOptions.HBL_DISCARD);

            // Allocate the index buffer
            switch (type)
            {
                case DomeType.Gradients:
                    sub.indexData.indexCount = (uint)(2 * segments * (segments - 1) * 3);
                    break;
                case DomeType.Starfield:
                    sub.indexData.indexCount = (uint)(2 * (segments - 1) * segments * 3);
                    break;
            }

            sub.indexData.indexBuffer = HardwareBufferManager.Singleton.CreateIndexBuffer(HardwareIndexBuffer.IndexType.IT_16BIT, sub.indexData.indexCount, HardwareIndexBuffer.Usage.HBU_STATIC_WRITE_ONLY, false);
            HardwareIndexBuffer ibuf = sub.indexData.indexBuffer;
            ushort* indices = (ushort*)ibuf.Lock(HardwareIndexBuffer.LockOptions.HBL_DISCARD);

            // Fill the buffers
            switch (type)
            {
                case DomeType.Gradients:
                    FillGradientsDomeBuffers(vertex, indices, segments);
                    break;
                case DomeType.Starfield:
                    FillStarfieldDomeBuffers(vertex, indices, segments);
                    break;
            }

            // Close the vertex buffer
            vbuf.Unlock();

            // Close the index buffer
            ibuf.Unlock();

            // Finishing it...
            sub.useSharedVertices = true;
            msh._setBounds(new AxisAlignedBox(new Vector3(-1, -1, -1), new Vector3(1, 1, 1)));
            msh._setBoundingSphereRadius(1);
            msh.Load();

            LogManager.Singleton.LogMessage(
                "Caelum: generateSphericDome DONE");
        }

        public static ColourValue GetInterpolatedColour(float fx, float fy, Image img, bool wrapX)
        {
            // Don't -> all the time, and avoid unsigned warnings
            int imgWidth = (int)img.Width;
            int imgHeight = (int)img.Height;

            // Calculate pixel y coord.
            int py = (int)Math.Floor(Math.Abs(fy) * (imgHeight - 1));

            // Snap to py image bounds.
            py = System.Math.Max(0, System.Math.Min(py, imgHeight - 1));

            // Get the two closest pixels on x.
            // px1 and px2 are the closest integer pixels to px.
            float px = fx * (img.Width - 1);
            int px1, px2;
            px1 = (int)Math.Floor(px);
            px2 = (int)Math.Ceiling(px);

            if (wrapX)
            {
                // Wrap x coords. The funny addition ensures that it does
                // "the right thing" for negative values.
                px1 = ((px1 % imgWidth) + imgWidth) % imgWidth;
                px2 = ((px2 % imgWidth) + imgWidth) % imgWidth;
            }
            else
            {
                px1 = System.Math.Max(0, System.Math.Min(px1, imgWidth - 1));
                px2 = System.Math.Max(0, System.Math.Min(px2, imgWidth - 1));
            }

            // Calculate the interpolated pixel
            ColourValue c1, c2, cf;
#if OGRE_1_6_5
            c1 = img.GetColourAt(px1, py, 0);
            c2 = img.GetColourAt(px2, py, 0);
#else
            c1 = img.GetColourAt((uint)px1, (uint)py, 0);
            c2 = img.GetColourAt((uint)px2, (uint)py, 0);
#endif

            // Blend the two pixels together.
            // diff is the weight between pixel 1 and pixel 2.
            float diff = px - px1;
            cf = (c1 * (1 - diff)) + (c2 * diff);

            return cf;
        }

#endregion Public Static Methods

#region Private Static Methods

        private static unsafe void FillGradientsDomeBuffers(float* vertex, ushort* indices, int segments)
        {
            float deltaLatitude = (float)Math.PI / (float)segments;
            float deltaLongitude = (float)(Math.PI * 2.0 / (float)segments);

            // Generate the rings
            for (int i = 1; i < segments; i++)
            {
                float r0 = (float)Mogre.Math.Sin(new Radian(i * deltaLatitude));
                float y0 = (float)Mogre.Math.Cos(new Radian(i * deltaLatitude));

                for (int j = 0; j < segments; j++)
                {
                    float x0 = r0 * (float)Mogre.Math.Sin(new Radian(j * deltaLongitude));
                    float z0 = r0 * (float)Mogre.Math.Cos(new Radian(j * deltaLongitude));

                    *vertex++ = x0;
                    *vertex++ = y0;
                    *vertex++ = z0;

                    *vertex++ = -x0;
                    *vertex++ = -y0;
                    *vertex++ = -z0;

                    *vertex++ = 0;
                    *vertex++ = 1 - y0;
                }
            }

            // Generate the "north pole"
            *vertex++ = 0; // Position
            *vertex++ = 1;
            *vertex++ = 0;
            *vertex++ = 0; // Normal
            *vertex++ = -1;
            *vertex++ = 0;
            *vertex++ = 0; // UV
            *vertex++ = 0;

            // Generate the "south pole"
            *vertex++ = 0; // Position
            *vertex++ = -1;
            *vertex++ = 0;
            *vertex++ = 0; // Normal
            *vertex++ = 1;
            *vertex++ = 0;
            *vertex++ = 0; // UV
            *vertex++ = 2;

            // Generate the mid segments
            for (int i = 0; i < segments - 2; i++)
            {
                for (int j = 0; j < segments; j++)
                {
                    *indices++ = (ushort)((segments * i) + j);
                    *indices++ = (ushort)((segments * i) + ((j + 1) % segments));
                    *indices++ = (ushort)((segments * (i + 1)) + ((j + 1) % segments));
                    *indices++ = (ushort)((segments * i) + j);
                    *indices++ = (ushort)((segments * (i + 1)) + ((j + 1) % segments));
                    *indices++ = (ushort)((segments * (i + 1)) + j);
                }
            }

            // Generate the upper cap
            for (int i = 0; i < segments; i++)
            {
                *indices++ = (ushort)(segments * (segments - 1));
                *indices++ = (ushort)((i + 1) % segments);
                *indices++ = (ushort)i;
            }

            // Generate the lower cap
            for (int i = 0; i < segments; i++)
            {
                *indices++ = (ushort)((segments * (segments - 1)) + 1);
                *indices++ = (ushort)((segments * (segments - 2)) + i);
                *indices++ = (ushort)((segments * (segments - 2)) + ((i + 1) % segments));
            }
        }

        private static unsafe void FillStarfieldDomeBuffers(float* vertex, ushort* indices, int segments)
        {
            float deltaLatitude = (float)Math.PI / segments;
            float deltaLongitude = (float)Math.PI * 2.0f / segments;

            // Generate the rings
            for (int i = 0; i <= segments; i++)
            {
                float r0 = (float)Mogre.Math.Sin(new Radian(i * deltaLatitude));
                float y0 = (float)Mogre.Math.Cos(new Radian(i * deltaLatitude));

                for (int j = 0; j <= segments; j++)
                {
                    float x0 = (float)r0 * (float)Mogre.Math.Sin(new Radian(j * deltaLongitude));
                    float z0 = (float)r0 * (float)Mogre.Math.Cos(new Radian(j * deltaLongitude));

                    *vertex++ = x0;
                    *vertex++ = y0;
                    *vertex++ = z0;

                    *vertex++ = -x0;
                    *vertex++ = -y0;
                    *vertex++ = -z0;

                    *vertex++ = (float)j / (float)segments;
                    *vertex++ = (float)(1 - ((y0 * 0.5) + 0.5));
                }
            }

            // Generate the mid segments
            int rowSize = (int)segments + 1;
            for (int i = 1; i < segments; i++)
            {
                for (int j = 0; j < segments; j++)
                {
                    int baseIdx = (rowSize * i) + j;
                    *indices++ = (ushort)baseIdx;
                    *indices++ = (ushort)(baseIdx + 1);
                    *indices++ = (ushort)(baseIdx + rowSize + 1);
                    *indices++ = (ushort)(baseIdx + 1);
                    *indices++ = (ushort)baseIdx;
                    *indices++ = (ushort)(baseIdx - rowSize);
                }
            }
        }

#endregion Private Static Methods

#endregion Methods
    }
}