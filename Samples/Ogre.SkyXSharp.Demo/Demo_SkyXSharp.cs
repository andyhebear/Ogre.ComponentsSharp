

namespace Ogre.SkyXSharp_Demo
{
    using System;
    using System.Collections.Generic;
    using System.Text;
    using Mogre;
    using ogre.BaseAppSharp;   
    using ogre.SkyXSharp;

    public class Demo_SkyXSharp : ogre.BaseAppSharp.BaseApplication
    //:ogre.BaseAppSharp.OgreWindow
    {

        public Demo_SkyXSharp() {
        }
        //public Demo_SkyXSharp(Point point, IntPtr handle)
        //    : base(point, handle) {

        //}
        //create base date
        CameraMan _cameraCtl;
        protected SkyX manager;
        private string TerrainMaterialName = "Terrain";
        protected override void ChooseSceneManager() {
            base.ChooseSceneManager();
            //mSceneMgr = mRoot.CreateSceneManager(SceneType.ST_EXTERIOR_CLOSE, "SceneMgr");
        }
        protected override void CreateScene() {
            // Set ambient light
            SceneMgr.AmbientLight = new ColourValue(0.7F, 0.7F, 0.7F);

            // Create a skydome
            //SceneMgr.SetSkyDome(true, "Examples/CloudySky", 5, 8);
            //SceneMgr.SetSkyBox(true, "Examples/StormySkyBox", 200f, true);
            SceneMgr.SetSkyBox(true, "Examples/CloudyNoonSkyBox", 200f, true);
            // Define a floor plane mesh
            Mogre.Plane p;
            p.normal = Vector3.UNIT_Y;
            p.d = 50f;
            Mogre.MeshManager.Singleton.CreatePlane("FloorPlane", ResourceGroupManager.DEFAULT_RESOURCE_GROUP_NAME, p, 1000F, 1000F, 20, 20, true, 1, 10F, 10F, Vector3.UNIT_Z);
            putMeshMat("FloorPlane", "Examples/GrassFloor", Vector3.ZERO, false);
            //
            // Create a light
            Light l = SceneMgr.CreateLight("MainLight");
            l.Type = (Light.LightTypes.LT_POINT);
            //l. = 200;
            l.Direction = (new Vector3(0, -1, 1).NormalisedCopy);
            l.DiffuseColour = (new ColourValue(0.5f, 0.5f, 0.5f));
            l.SpecularColour = (new ColourValue(0.1f, 0.1f, 0.1f));
            // Accept default settings: point light, white diffuse, just set position
            // NB I could attach the light to a SceneNode if I wanted it to move automatically with
            //  other objects, but I don't
            l.Position = new Vector3(20F, 30F, 20F);
            //SceneMgr.RootSceneNode.AttachObject(l);


            //throw new NotImplementedException();
            _cameraCtl = new CameraMan(base.Camera);
            _cameraCtl.FastMove = false;

            // Generates every type of primitive

            manager = new SkyX(base.mSceneMgr, base.mCamera);
            manager.Create();

            // Add our ground atmospheric scattering pass to terrain material
            //MaterialPtr material = MaterialManager.Singleton.GetByName(TerrainMaterialName);

            //manager.GpuManager.AddGroundPass(material.GetTechnique(0).CreatePass(), 5000, SceneBlendType.SBT_TRANSPARENT_COLOUR);
            // Create our terrain
            //mSceneMgr.SetWorldGeometry("Terrain.cfg");

            // Add a basic cloud layer
            manager.CloudsManager.Add(new CloudLayer.Options());

            //Add frame evnet
            
        }
        protected override void HandleInput(FrameEvent evt) {
            base.HandleInput(evt);
            if(base.mInput.IsKeyDown(MOIS.KeyCode.KC_1) && !(base.mInput.IsKeyDown(MOIS.KeyCode.KC_LSHIFT) || base.mInput.IsKeyDown(MOIS.KeyCode.KC_RSHIFT))) {
                manager.TimeMultiplier = 1.0f;
            }
            if(base.mInput.IsKeyDown(MOIS.KeyCode.KC_1) && (base.mInput.IsKeyDown(MOIS.KeyCode.KC_LSHIFT) || base.mInput.IsKeyDown(MOIS.KeyCode.KC_RSHIFT))) {
                manager.TimeMultiplier = -1.0f;
            }
        }
        protected override void Update(Mogre.FrameEvent evt) {
            //throw new NotImplementedException();
            _cameraCtl.UpdateCamera(evt.timeSinceLastFrame, base.Input);
            // Check camera height
            RaySceneQuery raySceneQuery = mSceneMgr.CreateRayQuery(new Ray(mCamera.Position + new Vector3(0, 1000, 0), Vector3.NEGATIVE_UNIT_Y));
            RaySceneQueryResult qryResult = raySceneQuery.Execute();

            RaySceneQueryResult.Iterator it = qryResult.Begin();
            if(it != qryResult.End() && it.Value.worldFragment != null) {
                if(mCamera.DerivedPosition.y < it.Value.worldFragment.singleIntersection.y + 30) {
                    mCamera.SetPosition(mCamera.Position.x,
                                        it.Value.worldFragment.singleIntersection.y + 30,
                                        mCamera.Position.z);
                }

                it.MoveNext();
            }

            //SkyX::AtmosphereManager::Options SkyXOptions = mSkyX->getAtmosphereManager()->getOptions();

            // Time
            //if(!showInformation) {
            //    manager.TimeMultiplier = 0.1f;
            //}
            //else {
            //    manager.TimeMultiplier = 0.0f;
            //}

            //textArea.Caption = GetConfigString();
            manager.Update(evt.timeSinceLastFrame);
        }
        //-------------------------------------------------------------------------------------


        void putMeshMat(string meshName, string matName, Vector3 position, bool castShadows) {
            Entity ent2 = mSceneMgr.CreateEntity(meshName + "_Entity", meshName);
            SceneNode sn = mSceneMgr.RootSceneNode.CreateChildSceneNode();
            sn.AttachObject(ent2);
            sn.Position = (position);
            ent2.SetMaterialName(matName);
            ent2.CastShadows = (castShadows);
        }

        protected override void OnDestory() {
            
        }
    }


}
