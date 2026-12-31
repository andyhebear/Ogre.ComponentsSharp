

namespace Ogre.CaelumSharp_Demo
{


    using System;
    using System.Collections.Generic;
    using System.Text;
    using System.Drawing;
    using ogre.BaseAppSharp;
    using ogre.CaelumSharp;
    using Mogre;
    public class Demo_CaelumSharp : ogre.BaseAppSharp.BaseApplication
    //:ogre.BaseAppSharp.OgreWindow
    {
        private CaelumSystem cs;
        public Demo_CaelumSharp() {
        }
        //public Demo_MogreProcedural(Point point, IntPtr handle)
        //    : base(point, handle) {

        //}
        //create base date
        CameraMan _cameraCtl;
        protected override void CreateCamera() {
            base.CreateCamera();
        }
        protected override void ChooseSceneManager() {
            base.ChooseSceneManager();
            // Get the SceneManager, in this case a generic one
            //this.sceneMgr = this.root.CreateSceneManager("TerrainSceneManager");
        }
        protected override void CreateScene() {
            // Set ambient light
            SceneMgr.AmbientLight = new ColourValue(0.7F, 0.7F, 0.7F);
            SceneMgr.ShadowTechnique = ShadowTechnique.SHADOWDETAILTYPE_TEXTURE;
            // Create a skydome
            //SceneMgr.SetSkyDome(true, "Examples/CloudySky", 5, 8);
            //SceneMgr.SetSkyBox(true, "Examples/StormySkyBox", 200f, true);
            SceneMgr.SetSkyBox(true, "Examples/CloudyNoonSkyBox", 200f, true);
            // Define a floor plane mesh
            Mogre.Plane p;
            p.normal = Vector3.UNIT_Y;
            p.d = 50f;
            MeshManager.Singleton.CreatePlane("FloorPlane", ResourceGroupManager.DEFAULT_RESOURCE_GROUP_NAME, p, 1000F, 1000F, 20, 20, true, 1, 10F, 10F, Vector3.UNIT_Z);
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
            //Default settings
            this.cs = new CaelumSystem(this.Root, this.SceneMgr, CaelumSystem.CaelumComponent.Default);
            this.cs.TimeScale = 60*60;
            
            // Load Script
            // CaelumSharp.CaelumScript.Singleton.Initialise();
            // cs = new CaelumSharp.CaelumSystem(root, sceneMgr, CaelumSystem.CaelumComponent.None);
            // CaelumScript.Singleton.LoadCaelumSystemFromScript(cs, "SandStormTest");

            this.cs.AttachViewport(this.Viewport);

            // Uncomment this if you use the DepthComposer
            // DepthComposerInstance inst = cs.DepthComposer.GetViewportInstance(this.viewport);
            // inst.GetDepthRenderer().ViewportVisibilityMask = 0x001000;
            // this.camera.FarClipDistance = 50000;

           


        }
        protected override void HookEvents() {
            base.HookEvents();
            this.Window.PreViewportUpdate += cs.PreViewportUpdate;
        }
        protected override void UnHookEvents() {
            base.UnHookEvents();
            this.Window.PreViewportUpdate -= cs.PreViewportUpdate;
        }
        protected override void Update(Mogre.FrameEvent evt) {
            //throw new NotImplementedException();
            _cameraCtl.UpdateCamera(evt.timeSinceLastFrame, base.Input);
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
            base.OnDestory();
        }
    }


}
