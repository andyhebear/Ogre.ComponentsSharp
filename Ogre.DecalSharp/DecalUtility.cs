using System;
using System.Collections.Generic;
using System.Text;
using Mogre;


namespace ogre.DecalSharp
{

    public class Triangle
    {
        //public:
        //    Triangle() { }
        public Triangle() { }
        //Triangle( const Ogre::Vector3& v1, const Ogre::Vector3& v2, const Ogre::Vector3& v3 )
        //{
        //    v[0] = v1;
        //    v[1] = v2;
        //    v[2] = v3;

        //    normal = ( v[1] - v[0] ).crossProduct( v[2] - v[0] );
        //    normal.normalise();
        //}
        public Triangle(Mogre.Vector3 v1, Mogre.Vector3 v2, Mogre.Vector3 v3) {
            v[0] = v1;
            v[1] = v2;
            v[2] = v3;

            normal = (v[1] - v[0]).CrossProduct(v[2] - v[0]);
            normal = normal.NormalisedCopy;
        }
        //Ogre::Vector3 v[3];
        public Mogre.Vector3[] v = new Mogre.Vector3[3];
        //Ogre::Vector3 normal;
        public Mogre.Vector3 normal=new Vector3(0f,0f,0f);
    }

    public struct UniquePoint
    {
        public static  UniquePoint Empty = new UniquePoint(new Vector3(0f,0f,0f),false);
        //public:        
        //UniquePoint( const Ogre::Vector3& vertex, bool edge )
        //{
        //    p = vertex;
        //    uvCoord.x = uvCoord.y = -1;

        //    isEdge = edge;
        //}
        public UniquePoint(Vector3 vertex, bool edge) {
            p = vertex;
            //uvCoord.x = uvCoord.y = -1;
            uvCoord = new Vector2(-1f, -1f);
            normal = new Vector3(0, 0, 0);
            isEdge = edge;
        }
        //Ogre::Vector3 p;
        public Mogre.Vector3 p;
        //Ogre::Vector3 normal;
        public Mogre.Vector3 normal;
        // Ogre::Vector2 uvCoord;
        public Mogre.Vector2 uvCoord;
        //bool isEdge;
        public bool isEdge;

        internal void setNormal(Vector3 up_index_normal) {
            //this.normal=new Vector3(up_index_normal.x,up_index_normal.y,up_index_normal.z);
            this.normal.x = up_index_normal.x;
            this.normal.y = up_index_normal.y;
            this.normal.z = up_index_normal.z;
        }
        internal void setNormal(float nx, float ny, float nz) {
            this.normal.x = nx;
            this.normal.y = ny;
            this.normal.z = nz;
        }
        internal void setuvCoord(Vector2 projectedPoint) {
            uvCoord.x = projectedPoint.x;
            uvCoord.y = projectedPoint.y;
        }
        internal void setuvCoord(float u, float v) {
            uvCoord.x = u;
            uvCoord.y = v;
        }
    }
    public enum eBT_PLANE_INTERSECTION_TYPE
    {
        BT_CONST_BACK_PLANE = 0,
        BT_CONST_COLLIDE_PLANE,
        BT_CONST_FRONT_PLANE
    }
    public class DecalPolygon
    {
        public DecalPolygon(Mogre.Vector3 normal) {
            norm = normal;
        }
        /// A list of indicies that index into the uniquePoints vector
        //std::vector< int > points;
        public List<int> points = new List<int>();
        public Mogre.Vector3 norm = new Vector3(0, 0, 0);
    }
    public class DecalUtility
    {
        public const int MAX_CLIPPED_POINTS = 100;
        public const float VEC_EPSILON = 0.001f; /// Used when comparing vectors for equality
        /// Set "true" for smooth shading (more efficient) and "false" for flat shading (less efficient)
        /// If "true", each face will share vertex indicies with averaged normals
        /// If set to "false", each face will need to send duplicated vertex information
        public const bool SHARE_VERTEX_NORMALS = true;

        /// Set "true" to save debug drawing information
        /// Should be "false" by default, unless you intend to draw debugging info
        /// You should not enable debug drawing for dynamic decals
        public const bool DEBUG_ENABLED = false;
        public const float BOX_PLANE_EPSILON = 0.000001f;

        /*! Vector blending
    Takes two vectors a, b, blends them together*/
        static public void vec_blend(Mogre.Vector3 vr, Mogre.Vector3 va, Mogre.Vector3 vb, float blend_factor) {
            vr = (1.0f - blend_factor) * va + blend_factor * vb;
        }


        ///// Clips a polygon against an edge plane
        //int plane_clip_polygon( const Ogre::Vector4 & plane, const Ogre::Vector3 * polygon_points, int polygon_point_count, Ogre::Vector3 * clipped);
        //! This function calcs the distance from a 3D plane
        static public void plane_clip_polygon_collect(
                                                              Mogre.Vector3 point0,
                                                              Mogre.Vector3 point1,
                                                              float dist0,
                                                              float dist1,
                                                              Mogre.Vector3[] clipped,
                                                              int clipped_count) {
            bool _prevclassif = (dist0 > float.Epsilon);//DBL_EPSILON);
            bool _classif = (dist1 > float.Epsilon);//DBL_EPSILON);
            if (_classif != _prevclassif) {
                float blendfactor = -dist0 / (dist1 - dist0);

                assert(clipped_count < MAX_CLIPPED_POINTS);
                vec_blend(clipped[clipped_count], point0, point1, blendfactor);
                clipped_count++;
            }
            if (!_classif) {
                assert(clipped_count < MAX_CLIPPED_POINTS);
                clipped[clipped_count] = point1;
                clipped_count++;
            }
        }

        static internal void assert(bool p) {
            throw new NotImplementedException();
        }

        static public float distance_point_plane(Vector4 plane, Vector3 point) {
            return point.DotProduct(new Vector3(plane.x, plane.y, plane.z)) - plane[3];
        }
        static public int plane_clip_polygon(
                                  Vector4 plane,
                                  Vector3[] polygon_points,
                                  int polygon_point_count,
                                  Vector3[] clipped) {
            int clipped_count = 0;


            //clip first point
            float firstdist = distance_point_plane(plane, polygon_points[0]);
            if (!(firstdist > float.Epsilon))//DBL_EPSILON))
        {
                assert(clipped_count < MAX_CLIPPED_POINTS);

                clipped[clipped_count] = polygon_points[0];
                clipped_count++;
            }

            float olddist = firstdist;
            for (int i = 1; i < polygon_point_count; i++) {
                float dist = distance_point_plane(plane, polygon_points[i]);

                plane_clip_polygon_collect(
                                              polygon_points[i - 1], polygon_points[i],
                                              olddist,
                                              dist,
                                              clipped,
                                              clipped_count);


                olddist = dist;
            }

            //RETURN TO FIRST point

            plane_clip_polygon_collect(
                                          polygon_points[polygon_point_count - 1], polygon_points[0],
                                          olddist,
                                          firstdist,
                                          clipped,
                                          clipped_count);

            return clipped_count;
        }
        ///Swap numbers
        static public void BT_SWAP_NUMBERS(ref float a, ref float b) {
            a = a + b;
            b = a - b;
            a = a - b;
        }

        static public bool TEST_CROSS_EDGE_BOX_MCR(Vector3 edge, Vector3 absolute_edge, Vector3 pointa, Vector3 pointb, Vector3 _extend,
                                   int i_dir_0, int i_dir_1, int i_comp_0, int i_comp_1) {
            float dir0 = -edge[i_dir_0];
            float dir1 = edge[i_dir_1];
            float pmin = pointa[i_comp_0] * dir0 + pointa[i_comp_1] * dir1;
            float pmax = pointb[i_comp_0] * dir0 + pointb[i_comp_1] * dir1;

            if (pmin > pmax) {
                BT_SWAP_NUMBERS(ref pmin, ref pmax);
            }

            float abs_dir0 = absolute_edge[i_dir_0];
            float abs_dir1 = absolute_edge[i_dir_1];
            float rad = _extend[i_comp_0] * abs_dir0 + _extend[i_comp_1] * abs_dir1;

            if (pmin > rad || -rad > pmax)
                return false;

            return true;
        }
        static public bool TEST_CROSS_EDGE_BOX_X_AXIS_MCR(Vector3 edge, Vector3 absolute_edge, Vector3 pointa,
                                          Vector3 pointb, Vector3 _extend) {
            return TEST_CROSS_EDGE_BOX_MCR(edge, absolute_edge, pointa, pointb, _extend, 2, 1, 1, 2);
        }

        static public bool TEST_CROSS_EDGE_BOX_Y_AXIS_MCR(Vector3 edge, Vector3 absolute_edge, Vector3 pointa,
                                            Vector3 pointb, Vector3 _extend) {
            return TEST_CROSS_EDGE_BOX_MCR(edge, absolute_edge, pointa, pointb, _extend, 0, 2, 2, 0);
        }

        static public bool TEST_CROSS_EDGE_BOX_Z_AXIS_MCR(Vector3 edge, Vector3 absolute_edge, Vector3 pointa,
                                            Vector3 pointb, Vector3 _extend) {
            return TEST_CROSS_EDGE_BOX_MCR(edge, absolute_edge, pointa, pointb, _extend, 1, 0, 0, 1);
        }
        static public void get_center_extend(Vector3 m_min, Vector3 m_max, out Vector3 center, out Vector3 extend) {
            center = (m_max + m_min) * 0.5f;
            extend = m_max - center;
        }
        static public void projection_interval(Vector3 m_min, Vector3 m_max, Vector3 direction, out float vmin, out float vmax) {
            Vector3 center = (m_max + m_min) * 0.5f;
            Vector3 extend = m_max - center;

            float _fOrigin = direction.DotProduct(center);
            float _fMaximumExtent = extend.DotProduct(new Vector3(fabs(direction.x), fabs(direction.y), fabs(direction.z)));
            vmin = _fOrigin - _fMaximumExtent;
            vmax = _fOrigin + _fMaximumExtent;
        }

        static internal float fabs(float p) {
            return Mogre.Math.Abs(p);
            //throw new NotImplementedException();
        }
        static public eBT_PLANE_INTERSECTION_TYPE plane_classify(Vector3 m_min, Vector3 m_max, Vector4 plane) {
            float _fmin, _fmax;
            projection_interval(m_min, m_max, new Vector3(plane.x, plane.y, plane.z), out _fmin, out _fmax);

            if (plane[3] > _fmax + BOX_PLANE_EPSILON) {
                return eBT_PLANE_INTERSECTION_TYPE.BT_CONST_BACK_PLANE; // 0
            }

            if (plane[3] + BOX_PLANE_EPSILON >= _fmin) {
                return eBT_PLANE_INTERSECTION_TYPE.BT_CONST_COLLIDE_PLANE; //1
            }
            return eBT_PLANE_INTERSECTION_TYPE.BT_CONST_FRONT_PLANE;//2
        }
        //! Simple test for planes.
        static public bool collide_plane(Vector3 m_min, Vector3 m_max, Vector4 plane) {
            eBT_PLANE_INTERSECTION_TYPE classify = plane_classify(m_min, m_max, plane);
            return (classify == eBT_PLANE_INTERSECTION_TYPE.BT_CONST_COLLIDE_PLANE);
        }
        ///// Return true if the triangle intsersects the given AABB
        //bool collide_triangle_exact( const Ogre::Vector3& m_min, const Ogre::Vector3& m_max, const Triangle& triangle);

        //! test for a triangle, with edges
        static public bool collide_triangle_exact(Vector3 m_min, Vector3 m_max, Triangle triangle) {

            //Ogre::Vector3 n = (triangle.v[1] - triangle.v[0]).crossProduct( triangle.v[2] - triangle.v[0] );
            //n.normalise();

            Vector3 n = triangle.normal;

            //Ogre::Vector4 triangle_plane( n.x, n.y, n.z, triangle.v[0].dotProduct( n ) );
            Vector4 triangle_plane = new Vector4(n.x, n.y, n.z, triangle.v[0].DotProduct(n));

            if (!collide_plane(m_min, m_max, triangle_plane))
                return false;

            Vector3 center, extends;
            get_center_extend(m_min, m_max, out center, out extends);


            //const Ogre::Vector3 v1(triangle.v[0] - center);
            Vector3 v1 = (triangle.v[0] - center);
            //const Ogre::Vector3 v2(triangle.v[1] - center);
            Vector3 v2 = (triangle.v[1] - center);
            //const Ogre::Vector3 v3(triangle.v[2] - center);
            Vector3 v3 = (triangle.v[2] - center);
            //First axis
            Vector3 diff = (v2 - v1);
            Vector3 abs_diff = new Vector3(fabs(diff.x), fabs(diff.y), fabs(diff.z)); //diff.absolute();
            //Test With X axis
            if (!TEST_CROSS_EDGE_BOX_X_AXIS_MCR(diff, abs_diff, v1, v3, extends))
                return false;
            //Test With Y axis
            if (!TEST_CROSS_EDGE_BOX_Y_AXIS_MCR(diff, abs_diff, v1, v3, extends))
                return false;

            //Test With Z axis
            if (!TEST_CROSS_EDGE_BOX_Z_AXIS_MCR(diff, abs_diff, v1, v3, extends))
                return false;


            diff = v3 - v2;
            abs_diff = new Vector3(fabs(diff.x), fabs(diff.y), fabs(diff.z)); //diff.absolute();
            //Test With X axis
            if (!TEST_CROSS_EDGE_BOX_X_AXIS_MCR(diff, abs_diff, v2, v1, extends))
                return false;

            //Test With Y axis
            if (!TEST_CROSS_EDGE_BOX_Y_AXIS_MCR(diff, abs_diff, v2, v1, extends))
                return false;
            //Test With Z axis
            if (!TEST_CROSS_EDGE_BOX_Z_AXIS_MCR(diff, abs_diff, v2, v1, extends))
                return false;

            diff = v1 - v3;
            abs_diff = new Vector3(fabs(diff.x), fabs(diff.y), fabs(diff.z)); //diff.absolute();
            //Test With X axis
            if (!TEST_CROSS_EDGE_BOX_X_AXIS_MCR(diff, abs_diff, v3, v2, extends))
                return false;
            //Test With Y axis
            if (!TEST_CROSS_EDGE_BOX_Y_AXIS_MCR(diff, abs_diff, v3, v2, extends))
                return false;
            //Test With Z axis
            if (!TEST_CROSS_EDGE_BOX_Z_AXIS_MCR(diff, abs_diff, v3, v2, extends))
                return false;

            return true;
        }
        //// Extract verticies and indicies from an Ogre3D Mesh into arrays
        //void extractTrianglesFromMesh( std::vector<Triangle>& triangleList, const Ogre::MeshPtr& mesh, const Ogre::Vector3 &position,
        //                         const Ogre::Quaternion &orient, Ogre::Vector3 scale);

        ///// Returns the area of a polygon
        //double area3D_Polygon( int n, const Ogre::Vector3* V, const Ogre::Vector3& N );
        static public float area3D_Polygon(int n, Vector3[] V, Vector3 N) {
            float area = 0;
            float an, ax, ay, az; // abs value of normal and its coords
            int coord; // coord to ignore: 1=x, 2=y, 3=z
            int i, j, k; // loop indices

            // select largest abs coordinate to ignore for projection
            ax = (N.x > 0 ? N.x : -N.x); // abs x-coord
            ay = (N.y > 0 ? N.y : -N.y); // abs y-coord
            az = (N.z > 0 ? N.z : -N.z); // abs z-coord

            coord = 3; // ignore z-coord
            if (ax > ay) {
                if (ax > az) coord = 1; // ignore x-coord
            }
            else if (ay > az) coord = 2; // ignore y-coord

            // compute area of the 2D projection
            for (i = 1, j = 2, k = 0; i <= n; i++, j++, k++)
                switch (coord) {
                    case 1:
                        area += (V[i].y * (V[j].z - V[k].z));
                        continue;
                    case 2:
                        area += (V[i].x * (V[j].z - V[k].z));
                        continue;
                    case 3:
                        area += (V[i].x * (V[j].y - V[k].y));
                        continue;
                }

            // scale to get area before projection
            an = sqrt(ax * ax + ay * ay + az * az); // length of normal vector
            switch (coord) {
                case 1:
                    area *= (an / (2 * ax));
                    break;
                case 2:
                    area *= (an / (2 * ay));
                    break;
                case 3:
                    area *= (an / (2 * az));
                    break;
                default:
                    break;
            }
            return fabs(area);
        }

        static internal float sqrt(float p) {
            return Mogre.Math.Sqrt(p);
            //throw new NotImplementedException();
        }
        ///// Check for duplicates
        //bool isDuplicate( const std::vector<UniquePoint>& uniquePoints, const Ogre::Vector3& p, int& duplicateIndex );
        //bool isDuplicate( const std::vector< Ogre::Vector3 >& points, const Ogre::Vector3& p );
        /// create a list of unique points, and a list of triangles with indicies into that list

        static public bool isDuplicate(List<UniquePoint> uniquePoints, Vector3 p, int duplicateIndex) {
            //std::vector<UniquePoint>::const_iterator iter;        
            int index = 0;
            //for (iter = uniquePoints.begin(); iter != uniquePoints.end(); ++iter)
            foreach (var iter in uniquePoints) {
                if (fabs(iter.p.x - p.x) < VEC_EPSILON && fabs(iter.p.y - p.y) < VEC_EPSILON && fabs(iter.p.z - p.z) < VEC_EPSILON) {
                    duplicateIndex = index;
                    return true;
                }

                ++index;
            }

            return false;
        }
        static public bool isDuplicate(List<Vector3> points, Vector3 p) {
            //std::vector< Ogre::Vector3 >::const_iterator iter;        
            //for (iter = points.begin(); iter != points.end(); ++iter)
            foreach (var iter in points) {
                if (fabs(iter.x - p.x) < VEC_EPSILON && fabs(iter.y - p.y) < VEC_EPSILON && fabs(iter.z - p.z) < VEC_EPSILON) {
                    return true;
                }

            }

            return false;
        }
        //double max( double a, double b );
        //double min( double a, double b );
        //double average( double a, double b );
        static public float max(float a, float b) {
            if (a > b)
                return a;

            return b;
        }

        static public float min(float a, float b) {
            if (a < b)
                return a;

            return b;
        }

        static public float average(float a, float b) {
            return (a + b) * 0.5f;
        }
        ///// Return true if the triangle's bounding box intersects the given AABB
        //bool collide_triangle_bounding_box( const Ogre::Vector3& aabbMin, const Ogre::Vector3& aabbMax, const Triangle& triangle );
        static public bool collide_triangle_bounding_box(Vector3 aabbMin, Vector3 aabbMax, Triangle triangle) {
            float minX, maxX, minY, maxY, minZ, maxZ, x, y, z;

            minX = maxX = triangle.v[0].x;
            minY = maxY = triangle.v[0].y;
            minZ = maxZ = triangle.v[0].z;

            for (int i = 1; i < 3; ++i) {
                x = triangle.v[i].x;
                y = triangle.v[i].y;
                z = triangle.v[i].z;

                if (x < minX)
                    minX = x;

                if (x > maxX)
                    maxX = x;

                if (y < minY)
                    minY = y;

                if (y > maxY)
                    maxY = y;

                if (z < minZ)
                    minZ = z;

                if (z > maxZ)
                    maxZ = z;
            }

            if (minX > aabbMax.x || maxX < aabbMin.x || minY > aabbMax.y ||
                maxY < aabbMin.y || minZ > aabbMax.z || maxZ < aabbMin.z) {
                return false;
            }

            return true;
        }
        // Extract verticies and indicies from an Ogre3D Mesh into arrays
        /// This is a modified version taken from the Ogre wiki
        static public unsafe void extractTrianglesFromMesh(List<Triangle> triangleList, MeshPtr mesh,
                                   Vector3 position,
                                   Quaternion orient,
                                   Vector3 scale) {

            bool added_shared = false;
            //size_t current_offset = 0;
            //size_t shared_offset = 0;
            //size_t next_offset = 0;
            //size_t index_offset = 0;

            //size_t index_count = 0;
            //size_t vertex_count = 0;
            uint current_offset = 0;
            uint shared_offset = 0;
            uint next_offset = 0;
            uint index_offset = 0;

            uint index_count = 0;
            uint vertex_count = 0;
            // Calculate how many vertices and indices we're going to need
            for (ushort i = 0; i < mesh.NumSubMeshes; ++i) {
                SubMesh submesh = mesh.GetSubMesh(i);

                // We only need to add the shared vertices once
                if (submesh.useSharedVertices) {
                    if (!added_shared) {
                        vertex_count += mesh.sharedVertexData.vertexCount;
                        added_shared = true;
                    }
                }
                else {
                    vertex_count += submesh.vertexData.vertexCount;
                }

                // Add the indices
                index_count += submesh.indexData.indexCount;
            }


            // Allocate space for the vertices and indices
            Vector3[] vertices = new Vector3[vertex_count];
            ulong[] indices = new ulong[index_count];

            added_shared = false;

            // Run through the submeshes again, adding the data into the arrays
            for (ushort i = 0; i < mesh.NumSubMeshes; ++i) {
                SubMesh submesh = mesh.GetSubMesh(i);

                VertexData vertex_data = submesh.useSharedVertices ? mesh.sharedVertexData : submesh.vertexData;

                if ((!submesh.useSharedVertices) || (submesh.useSharedVertices && !added_shared)) {
                    if (submesh.useSharedVertices) {
                        added_shared = true;
                        shared_offset = current_offset;
                    }

                    VertexElement posElem =
                    vertex_data.vertexDeclaration.FindElementBySemantic(VertexElementSemantic.VES_POSITION);

                    HardwareVertexBufferSharedPtr vbuf =
                    vertex_data.vertexBufferBinding.GetBuffer(posElem.Source);

                    //unsigned char* vertex =
                    //static_cast<unsigned char*>(vbuf->lock(Ogre::HardwareBuffer::HBL_READ_ONLY));
                    byte* vertex = (byte*)vbuf.Lock(HardwareBuffer.LockOptions.HBL_READ_ONLY);
                    // There is _no_ baseVertexPointerToElement() which takes an Ogre::Real or a double
                    // as second argument. So make it float, to avoid trouble when Ogre::Real will
                    // be comiled/typedefed as double:
                    // Ogre::Real* pReal;
                    float* pReal;

                    for (uint j = 0; j < vertex_data.vertexCount; ++j, vertex += vbuf.VertexSize) {
                        posElem.BaseVertexPointerToElement(vertex, &pReal);

                        Vector3 pt = new Vector3(pReal[0], pReal[1], pReal[2]);

                        vertices[current_offset + j] = (orient * (pt * scale)) + position;
                    }

                    vbuf.Unlock();
                    next_offset += vertex_data.vertexCount;
                }


                IndexData index_data = submesh.indexData;
                uint numTris = index_data.indexCount / 3;
                HardwareIndexBufferSharedPtr ibuf = index_data.indexBuffer;

                bool use32bitindexes = (ibuf.Type == HardwareIndexBuffer.IndexType.IT_32BIT);

                //unsigned long* pLong = static_cast<unsigned long*>(ibuf->lock(Ogre::HardwareBuffer::HBL_READ_ONLY));
                ulong* pLong = (ulong*)(ibuf.Lock(HardwareBuffer.LockOptions.HBL_READ_ONLY));
                //unsigned short* pShort = reinterpret_cast<unsigned short*>(pLong);
                ushort* pShort = (ushort*)pLong;

                uint offset = (submesh.useSharedVertices) ? shared_offset : current_offset;

                if (use32bitindexes) {
                    for (uint k = 0; k < numTris * 3; ++k) {
                        //indices[index_offset++] = pLong[k] + static_cast<unsigned long>(offset);
                        indices[index_offset++] = pLong[k] + (ulong)(offset);
                    }
                }
                else {
                    for (uint k = 0; k < numTris * 3; ++k) {
                        //indices[index_offset++] = static_cast<unsigned long>(pShort[k]) +
                        //static_cast<unsigned long>(offset);
                        indices[index_offset++] = (ulong)(pShort[k]) + (ulong)offset;
                    }
                }

                ibuf.Unlock();
                current_offset = next_offset;
            }


            Vector3[] vertexPos = new Vector3[3];
            Vector3 v;

            for (uint i = 0; i < index_count; i += 3) {
                for (int k = 0; k < 3; ++k) {
                    v = vertices[indices[i + k]];
                    vertexPos[k] = v;
                }

                //triangleList.push_back( Triangle( vertexPos[0], vertexPos[1], vertexPos[2] ) );
                triangleList.Add(new Triangle(vertexPos[0], vertexPos[1], vertexPos[2]));
            }

            //delete [] vertices;
            //delete [] indices;

        }
        ///// Create a cube object, used for debug drawing
        //Ogre::ManualObject* createCubeMesh(Ogre::SceneManager* sceneMgr, const Ogre::Vector3&pos, float size, Ogre::ColourValue color,
        //                                   Ogre::ManualObject* moDebug = 0, int offset = 0);
        static public ManualObject createCubeMesh(SceneManager sceneMgr, Vector3 pos, float size, ColourValue color,
                                              ManualObject moDebug, int offset) {
            bool seperateSequence = false;

            if (moDebug == null) {
                seperateSequence = true;
                moDebug = sceneMgr.CreateManualObject("decal_debug_" + Guid.NewGuid().ToString("N"));
            }

            if (seperateSequence)
                moDebug.Begin("decal_debug_draw", RenderOperation.OperationTypes.OT_TRIANGLE_LIST);

            float z1 = pos.z - size;
            float z2 = pos.z + size;

            float x1 = pos.x - size;
            float x2 = pos.x + size;

            float y1 = pos.y - size;
            float y2 = pos.y + size;


            moDebug.Position(x1, y1, z1); // 0
            moDebug.Colour(color);
            moDebug.Position(x2, y1, z1); // 1
            moDebug.Colour(color);
            moDebug.Position(x2, y2, z1); // 2
            moDebug.Colour(color);
            moDebug.Position(x1, y2, z1); // 3
            moDebug.Colour(color);

            moDebug.Position(x1, y1, z2); // 4
            moDebug.Colour(color);
            moDebug.Position(x2, y1, z2); // 5
            moDebug.Colour(color);
            moDebug.Position(x2, y2, z2); // 6
            moDebug.Colour(color);
            moDebug.Position(x1, y2, z2); // 7
            moDebug.Colour(color);

            moDebug.Triangle((ushort)(0 + offset), (ushort)(2 + offset), (ushort)(1 + offset));
            moDebug.Triangle((ushort)(0 + offset), (ushort)(3 + offset), (ushort)(2 + offset));

            moDebug.Triangle((ushort)(0 + offset), (ushort)(4 + offset), (ushort)(7 + offset));
            moDebug.Triangle((ushort)(0 + offset), (ushort)(7 + offset), (ushort)(3 + offset));

            moDebug.Triangle((ushort)(3 + offset), (ushort)(7 + offset), (ushort)(6 + offset));

            moDebug.Triangle((ushort)(3 + offset), (ushort)(6 + offset), (ushort)(2 + offset));

            moDebug.Triangle((ushort)(0 + offset), (ushort)(1 + offset), (ushort)(4 + offset));
            moDebug.Triangle((ushort)(1 + offset), (ushort)(5 + offset), (ushort)(4 + offset));

            moDebug.Triangle((ushort)(1 + offset), (ushort)(6 + offset), (ushort)(5 + offset));
            moDebug.Triangle((ushort)(1 + offset), (ushort)(2 + offset), (ushort)(6 + offset));

            moDebug.Triangle((ushort)(7 + offset), (ushort)(4 + offset), (ushort)(5 + offset));
            moDebug.Triangle((ushort)(5 + offset), (ushort)(6 + offset), (ushort)(7 + offset));

            if (seperateSequence)
                moDebug.End();

            return moDebug;

        }

        internal static int rand() {
            return (int)Mogre.Math.RangeRandom(0f, 10000f);
            //throw new NotImplementedException();
        }
    }
}
