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
    using System.Collections.Generic;
    using System.Collections.ObjectModel;
    using System.Globalization;
    using System.IO;
    using System.Reflection;
    using System.Text.RegularExpressions;

    using Mogre;

    public class CaelumScript
    {
        #region Fields

        private static CaelumScript singleton;

        private ScriptNodeCollection scriptAbstractDictionary;
        private ScriptNodeCollection scriptDictionary;

        #endregion Fields

        #region Constructors

        private CaelumScript()
        {
            this.scriptDictionary = new ScriptNodeCollection();

            Type t;

            // System
            t = typeof(CaelumSystem);
            this.PropertyInfoSystem = new Dictionary<string, PropertyInfo>();
            this.PropertyInfoSystem.Add("time_scale", t.GetProperty("TimeScale"));
            this.PropertyInfoSystem.Add("julian_day", t.GetProperty("JulianDay"));
            this.PropertyInfoSystem.Add("latitude", t.GetProperty("ObserverLatitude"));
            this.PropertyInfoSystem.Add("longitude", t.GetProperty("ObserverLongitude"));
            this.PropertyInfoSystem.Add("global_fog_density_multiplier", t.GetProperty("GlobalFogDensityMultiplier"));
            this.PropertyInfoSystem.Add("global_fog_colour_multiplier", t.GetProperty("GlobalFogColourMultiplier"));
            this.PropertyInfoSystem.Add("manage_scene_fog", t.GetProperty("ManageSceneFog"));
            this.PropertyInfoSystem.Add("scene_fog_density_multiplier", t.GetProperty("SceneFogDensityMultiplier"));
            this.PropertyInfoSystem.Add("scene_fog_colour_multiplier", t.GetProperty("SceneFogColourMultiplier"));
            this.PropertyInfoSystem.Add("ground_fog_density_multiplier", t.GetProperty("GroundFogDensityMultiplier"));
            this.PropertyInfoSystem.Add("ground_fog_colour_multiplier", t.GetProperty("GroundFogColourMultiplier"));
            this.PropertyInfoSystem.Add("manage_ambient_light", t.GetProperty("ManageAmbientLight"));
            this.PropertyInfoSystem.Add("minimum_ambient_light", t.GetProperty("MinimumAmbientLight"));
            this.PropertyInfoSystem.Add("ensure_single_light_source", t.GetProperty("EnsureSingleLightSource"));
            this.PropertyInfoSystem.Add("ensure_single_shadow_source", t.GetProperty("EnsureSingleShadowSource"));

            // PointStarField
            t = typeof(PointStarfield);
            this.PropertyInfoPointStarfield = new Dictionary<string, PropertyInfo>();
            this.PropertyInfoPointStarfield.Add("magnitude_scale", t.GetProperty("MagnitudeScale"));
            this.PropertyInfoPointStarfield.Add("mag0_pixel_size", t.GetProperty("Mag0PixelSize"));
            this.PropertyInfoPointStarfield.Add("min_pixel_size", t.GetProperty("MinPixelSize"));
            this.PropertyInfoPointStarfield.Add("max_pixel_size", t.GetProperty("MaxPixelSize"));
            this.PropertyInfoPointStarfield.Add("latitude", t.GetProperty("ObserverLatitude"));
            this.PropertyInfoPointStarfield.Add("longitude", t.GetProperty("ObserverLongitude"));
            this.PropertyInfoPointStarfield.Add("observer_position_rebuild_delta", t.GetProperty("ObserverPositionRebuildDelta"));

            // BaseSkyLight
            t = typeof(BaseSkyLight);
            this.PropertyInfoBaseSkyLight = new Dictionary<string, PropertyInfo>();
            this.PropertyInfoBaseSkyLight.Add("ambient_multiplier", t.GetProperty("AmbientMultiplier"));
            this.PropertyInfoBaseSkyLight.Add("specular_multiplier", t.GetProperty("SpecularMultiplier"));
            this.PropertyInfoBaseSkyLight.Add("diffuse_multiplier", t.GetProperty("DiffuseMultiplier"));
            this.PropertyInfoBaseSkyLight.Add("light_colour", t.GetProperty("LightColour"));
            this.PropertyInfoBaseSkyLight.Add("body_colour", t.GetProperty("BodyColour"));
            this.PropertyInfoBaseSkyLight.Add("auto_disable_threshold", t.GetProperty("AutoDisableThreshold"));
            this.PropertyInfoBaseSkyLight.Add("auto_disable", t.GetProperty("AutoDisable"));

            // GroundFog
            t = typeof(GroundFog);
            this.PropertyInfoGroundFog = new Dictionary<string, PropertyInfo>();
            this.PropertyInfoGroundFog.Add("density", t.GetProperty("Density"));
            this.PropertyInfoGroundFog.Add("vertical_decay", t.GetProperty("VerticalDecay"));
            this.PropertyInfoGroundFog.Add("ground_level", t.GetProperty("GroundLevel"));
            this.PropertyInfoGroundFog.Add("colour", t.GetProperty("Colour"));

            // DepthComposer
            t = typeof(DepthComposer);
            this.PropertyInfoDepthComposer = new Dictionary<string, PropertyInfo>();
            this.PropertyInfoDepthComposer.Add("debug_depth_render", t.GetProperty("DebugDepthRender"));
            this.PropertyInfoDepthComposer.Add("haze_enabled", t.GetProperty("SkyDomeHazeEnabled"));
            this.PropertyInfoDepthComposer.Add("haze_colour", t.GetProperty("HazeColour"));
            this.PropertyInfoDepthComposer.Add("haze_sun_direction", t.GetProperty("SunDirection"));
            this.PropertyInfoDepthComposer.Add("ground_fog_enabled", t.GetProperty("GroundFogEnabled"));
            this.PropertyInfoDepthComposer.Add("ground_fog_density", t.GetProperty("GroundFogDensity"));
            this.PropertyInfoDepthComposer.Add("ground_fog_vertical_decay", t.GetProperty("GroundFogVerticalDecay"));
            this.PropertyInfoDepthComposer.Add("ground_fog_base_level", t.GetProperty("GroundFogBaseLevel"));
            this.PropertyInfoDepthComposer.Add("ground_fog_colour", t.GetProperty("GroundFogColour"));

            // Precipitation
            t = typeof(PrecipitationController);
            this.PropertyInfoPrecipitation = new Dictionary<string, PropertyInfo>();
            this.PropertyInfoPrecipitation.Add("texture", t.GetProperty("TextureName"));
            this.PropertyInfoPrecipitation.Add("precipitation_colour", t.GetProperty("Colour"));
            this.PropertyInfoPrecipitation.Add("falling_speed", t.GetProperty("Speed"));
            this.PropertyInfoPrecipitation.Add("wind_speed", t.GetProperty("WindSpeed"));
            this.PropertyInfoPrecipitation.Add("camera_speed_scale", t.GetProperty("CameraSpeedScale"));
            this.PropertyInfoPrecipitation.Add("intensity", t.GetProperty("Intensity"));
            this.PropertyInfoPrecipitation.Add("auto_disable_intensity", t.GetProperty("AutoDisableThreshold"));
            this.PropertyInfoPrecipitation.Add("falling_direction", t.GetProperty("FallingDirection"));

            // FlatCloudLayer
            t = typeof(FlatCloudLayer);
            this.PropertyInfoFlatCloudLayer = new Dictionary<string, PropertyInfo>();
            this.PropertyInfoFlatCloudLayer.Add("height", t.GetProperty("Height"));
            this.PropertyInfoFlatCloudLayer.Add("coverage", t.GetProperty("CloudCover"));
            this.PropertyInfoFlatCloudLayer.Add("cloud_cover_visibility_threshold", t.GetProperty("CloudCoverVisibilityThreshold"));
            this.PropertyInfoFlatCloudLayer.Add("cloud_cover_lookup", t.GetProperty("CloudCoverLookup"));
            this.PropertyInfoFlatCloudLayer.Add("sun_direction", t.GetProperty("SunDirection"));
            this.PropertyInfoFlatCloudLayer.Add("sun_light_colour", t.GetProperty("SunLightColour"));
            this.PropertyInfoFlatCloudLayer.Add("sun_sphere_colour", t.GetProperty("SunSphereColour"));
            this.PropertyInfoFlatCloudLayer.Add("fog_colour", t.GetProperty("FogColour"));
            this.PropertyInfoFlatCloudLayer.Add("cloud_speed", t.GetProperty("CloudSpeed"));
            this.PropertyInfoFlatCloudLayer.Add("blend_time", t.GetProperty("CloudBlendTime"));
            this.PropertyInfoFlatCloudLayer.Add("mesh_width", t.GetProperty("MeshWidth"));
            this.PropertyInfoFlatCloudLayer.Add("mesh_height", t.GetProperty("MeshHeight"));
            this.PropertyInfoFlatCloudLayer.Add("mesh_width_segments", t.GetProperty("MeshWidthSegments"));
            this.PropertyInfoFlatCloudLayer.Add("mesh_height_segments", t.GetProperty("MeshHeightSegments"));
            this.PropertyInfoFlatCloudLayer.Add("cloud_uv_factor", t.GetProperty("CloudUVFactor"));
            this.PropertyInfoFlatCloudLayer.Add("height_red_factor", t.GetProperty("HeightRedFactor"));
            this.PropertyInfoFlatCloudLayer.Add("near_fade_dist", t.GetProperty("NearFadeDist"));
            this.PropertyInfoFlatCloudLayer.Add("far_fade_dist", t.GetProperty("FarFadeDist"));
            this.PropertyInfoFlatCloudLayer.Add("fade_dist_measurement_vector", t.GetProperty("FadeDistMeasurementVector"));

            // SkyDome
            t = typeof(SkyDome);
            this.PropertyInfoSkyDome = new Dictionary<string, PropertyInfo>();
            this.PropertyInfoSkyDome.Add("sun_direction", t.GetProperty("SunDirection"));
            this.PropertyInfoSkyDome.Add("haze_colour", t.GetProperty("HazeColour"));
            this.PropertyInfoSkyDome.Add("sky_gradients_image", t.GetProperty("SkyGradientsImage"));
            this.PropertyInfoSkyDome.Add("atmosphere_depth_image", t.GetProperty("AtmosphereDepthImage"));
            this.PropertyInfoSkyDome.Add("haze_enabled", t.GetProperty("HazeEnabled"));
        }

        #endregion Constructors

        #region Properties

        #region Public Static Properties

        public static CaelumScript Singleton
        {
            get
            {
                if (singleton == null)
                {
                    singleton = new CaelumScript();
                }

                return singleton;
            }
        }

        #endregion Public Static Properties

        #region Private Properties

        private Dictionary<string, PropertyInfo> PropertyInfoBaseSkyLight
        {
            get; set;
        }

        private Dictionary<string, PropertyInfo> PropertyInfoDepthComposer
        {
            get; set;
        }

        private Dictionary<string, PropertyInfo> PropertyInfoFlatCloudLayer
        {
            get; set;
        }

        private Dictionary<string, PropertyInfo> PropertyInfoGroundFog
        {
            get; set;
        }

        private Dictionary<string, PropertyInfo> PropertyInfoPointStarfield
        {
            get; set;
        }

        private Dictionary<string, PropertyInfo> PropertyInfoPrecipitation
        {
            get; set;
        }

        private Dictionary<string, PropertyInfo> PropertyInfoSkyDome
        {
            get; set;
        }

        private Dictionary<string, PropertyInfo> PropertyInfoSystem
        {
            get; set;
        }

        #endregion Private Properties

        #endregion Properties

        #region Methods

        #region Public Methods

        public void Destroy()
        {
            singleton = null;
        }

        public void LoadCaelumSystemFromScript(CaelumSystem caelumSystem, string scriptName)
        {
            if (this.scriptDictionary.Contains(scriptName))
            {
                this.ParseSystem(caelumSystem, this.scriptDictionary[scriptName]);
            }
            else
            {
                LogManager.Singleton.LogMessage("CaelumSharp import error: Script \"" + scriptName + "\" is not defined.");
            }
        }

        public void LoadScript(string scriptFile)
        {
            using (DataStreamPtr s = ResourceGroupManager.Singleton.OpenResource(scriptFile))
            {
                string script = this.CleanUp(s.AsString);
                this.ProcessScript(script);
            }

            if (this.scriptAbstractDictionary != null)
            {
                this.scriptAbstractDictionary.Clear();
            }
        }

        #endregion Public Methods

        #region Private Methods

        private bool CatchAllGroups(ref string content, out string groupTitle, out string groupContent)
        {
            bool ready = false;
            int skippedBrackets = 0;
            string pattern;
            int openBrackets, closeBrackets;
            Match catched;
            string groupBlock = string.Empty;
            groupTitle = string.Empty;
            groupContent = string.Empty;

            // -- search end of block "}" and skip all subgroups --
            while (!ready)
            {
                pattern = this.CreatePattern(skippedBrackets);
                catched = Regex.Match(content, pattern, RegexOptions.Singleline | RegexOptions.IgnorePatternWhitespace);

                // -- check if there is no more content --
                if (!catched.Success)
                {
                    return false;
                }

                // -- check if count of opening and closing brackets is the same --
                openBrackets = Regex.Matches(catched.Value, @"\{").Count;
                closeBrackets = Regex.Matches(catched.Value, @"\}").Count;

                if (openBrackets == closeBrackets)
                {
                    // we got a valid match now!
                    groupBlock = catched.Groups[0].Value;  // save the block

                    // get title of group
                    groupTitle = Regex.Match(groupBlock, @" \s*  ([^{\n]*)  \s* ", RegexOptions.IgnorePatternWhitespace).Groups[1].Value;

                    // get content of group
                    groupContent = Regex.Match(groupBlock, @"\{  (.*)  \}", RegexOptions.IgnorePatternWhitespace | RegexOptions.Singleline).Groups[1].Value;

                    // remove the found group
                    string rem = content.Substring(catched.Index, catched.Length);
                    content = content.Replace(rem, string.Empty);

                    ready = true;
                }

                // -- check for invalide syntax --
                if (openBrackets < closeBrackets)
                {
                    LogManager.Singleton.LogMessage("CaelumSharp import error: Syntax problem in config file. Missing closing bracket or empty file.");
                }

                skippedBrackets++;
            }

            return true;
        }

        private string CleanUp(string script)
        {
            // use uniform style for line breaks
            script = Regex.Replace(script, "\r\n", "\n");

            // remove single line comments  (everything after "//" until end of line;  whitespaces in front of "//", too)
            script = Regex.Replace(script, @"\s*//.*$", string.Empty, RegexOptions.Multiline);

            // remove multiline comments (everything between "/*" and "*/")
            script = Regex.Replace(script, @"/ \*  .*?  \* /", string.Empty, RegexOptions.Singleline | RegexOptions.IgnorePatternWhitespace);

            return script;
        }

        private ScriptNode ConvertToNode(string nodeContent)
        {
            ScriptNode node = new ScriptNode();
            node.Nodes = new ScriptNodeCollection();

            string title, content;
            int groupcount = 0;

            while (this.CatchAllGroups(ref nodeContent, out title, out content))
            {
                ScriptNode buf = new ScriptNode();
                buf.Name = this.GetNameFromTitle(title);

                // Special behaviour for cloud system, since they contain subnodes
                // TODO make this more generic
                if (buf.Name == "cloud_system")
                {
                    buf = this.ConvertToNode(content);
                    buf.Name = "cloud_system";
                }
                else if (buf.Name == "cloud_layer")
                {
                    buf.Name += groupcount;
                    buf.Values = this.ConvertToValueDictionary(content);
                }
                else
                {
                    buf.Values = this.ConvertToValueDictionary(content);
                }

                node.Nodes.Add(buf);

                groupcount++;
            }

            node.Values = this.ConvertToValueDictionary(nodeContent);
            return node;
        }

        private Dictionary<string, string[]> ConvertToValueDictionary(string nodeContent)
        {
            Dictionary<string, string[]> valuedict = new Dictionary<string, string[]>();

            using (StringReader sr = new StringReader(nodeContent))
            {
                string line;
                while ((line = sr.ReadLine()) != null)
                {
                    line = line.Trim();

                    if (!string.IsNullOrEmpty(line))
                    {
                        // split values into array
                        string[] valuebuf = line.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

                        // copy values to array
                        // expect the first string to be the name
                        string[] values = new string[valuebuf.Length - 1];
                        for (int i = 1; i < valuebuf.Length; i++)
                        {
                            values[i - 1] = valuebuf[i];
                        }

                        // add array to dictionary
                        valuedict.Add(valuebuf[0], values);
                    }
                }
            }

            return valuedict;
        }

        private string CreatePattern(int countOfBrackets)
        {
            string pattern = @" \s*  ([^{\n]*)  \s* "   // catch group title
                + @" \{  (##)  \} ";         // catch content

            string addBracketPattern = @" .*? \} ## ";  // skip one more bracket "}"

            for (int i = 0; i < countOfBrackets; i++)
            {
                pattern = Regex.Replace(pattern, "##", addBracketPattern);
            }

            pattern = Regex.Replace(pattern, "##", "[^}]*");  // catch content after last skipped bracket
            return pattern;
        }

        private string GetInheritenceNameFromTitle(string title)
        {
            return Regex.Replace(title, @"(.*:\s*)+", string.Empty).Trim();
        }

        private string GetNameFromTitle(string title)
        {
            return Regex.Replace(title, @"((abstract\s*)?(caelum_sky_system\s*)?)?(\s*:+\s*\S*)?", string.Empty).Trim();
        }

        private void LogArgumentCountMismatch(string name, int count, params int[] expected)
        {
            string text = expected[0].ToString();

            if (expected.Length > 1)
            {
                for (int i = 1; i < expected.Length - 1; i++)
                {
                    text += ", " + i.ToString();
                }

                text += " or " + expected[expected.Length - 1].ToString();
            }

            LogManager.Singleton.LogMessage("CaelumSharp script parse error: Argument count mismatch for property \"" + name + "\". Was: " + count + ". Expected: " + text);
        }

        private ScriptNode MergeNodes(ScriptNode node, ScriptNode baseNode)
        {
            ScriptNode mergeResult = this.MergeValues(node, baseNode);
            mergeResult.Name = node.Name;

            if (node.Nodes != null)
            {
                foreach (ScriptNode sn in node.Nodes)
                {
                    ScriptNode bufnode;

                    if (!mergeResult.Nodes.Contains(sn.Name))
                    {
                        // node isn't definied in base
                        bufnode = (ScriptNode)sn.Clone();
                    }
                    else
                    {
                        if (sn.Nodes != null)
                        {
                            bufnode = this.MergeNodes(sn, mergeResult.Nodes[sn.Name]);
                        }
                        else
                        {
                            bufnode = this.MergeValues(sn, mergeResult.Nodes[sn.Name]);
                        }

                        mergeResult.Nodes.Remove(sn.Name);
                    }

                    mergeResult.Nodes.Add(bufnode);
                }
            }

            return mergeResult;
        }

        private ScriptNode MergeValues(ScriptNode node, ScriptNode baseNode)
        {
            ScriptNode bufnode = (ScriptNode)baseNode.Clone();
            foreach (KeyValuePair<string, string[]> kvp in node.Values)
            {
                if (!bufnode.Values.ContainsKey(kvp.Key))
                {
                    // value isn't definied in base
                    bufnode.Values.Add(kvp.Key, kvp.Value);
                }
                else
                {
                    bufnode.Values[kvp.Key] = kvp.Value;
                }
            }

            return bufnode;
        }

        private void ParseCloudLayer(CaelumSystem caelumSystem, Dictionary<string, string[]> values)
        {
            FlatCloudLayer fcl = new FlatCloudLayer(caelumSystem.GetSceneMgr(), caelumSystem.GetCaelumGroundNode(), false);
            this.ParseValue(fcl, this.PropertyInfoFlatCloudLayer, values);

            caelumSystem.CloudSystem.AddLayer(fcl);
            fcl.EnsureGeometry();
        }

        private void ParseNode(CaelumSystem caelumSystem, ScriptNode node)
        {
            switch (node.Name)
            {
                case "point_starfield":
                    caelumSystem.PointStarfield = new PointStarfield(caelumSystem.GetSceneMgr(), caelumSystem.GetCaelumCameraNode());
                    this.ParseValue(caelumSystem.PointStarfield, this.PropertyInfoPointStarfield, node.Values);
                    break;

                case "sun":
                    caelumSystem.Sun = new SpriteSun(caelumSystem.GetSceneMgr(), caelumSystem.GetCaelumCameraNode());
                    this.ParseValue(caelumSystem.Sun, this.PropertyInfoBaseSkyLight, node.Values);
                    break;

                case "moon":
                    caelumSystem.Moon = new Moon(caelumSystem.GetSceneMgr(), caelumSystem.GetCaelumCameraNode());
                    this.ParseValue(caelumSystem.Moon, this.PropertyInfoBaseSkyLight, node.Values);
                    break;

                case "ground_fog":
                    caelumSystem.GroundFog = new GroundFog(caelumSystem.GetSceneMgr(), caelumSystem.GetCaelumCameraNode());
                    this.ParseValue(caelumSystem.GroundFog, this.PropertyInfoGroundFog, node.Values);
                    break;

                case "depth_composer":
                    caelumSystem.DepthComposer = new DepthComposer(caelumSystem.GetSceneMgr());
                    this.ParseValue(caelumSystem.DepthComposer, this.PropertyInfoDepthComposer, node.Values);
                    break;

                case "precipitation":
                    caelumSystem.PrecipitationController = new PrecipitationController(caelumSystem.GetSceneMgr());
                    this.ParseValue(caelumSystem.PrecipitationController, this.PropertyInfoPrecipitation, node.Values);
                    break;

                case "sky_dome":
                    caelumSystem.SkyDome = new SkyDome(caelumSystem.GetSceneMgr(), caelumSystem.GetCaelumCameraNode());
                    this.ParseValue(caelumSystem.SkyDome, this.PropertyInfoSkyDome, node.Values);
                    break;

                case "cloud_system":
                    caelumSystem.CloudSystem = new CloudSystem(caelumSystem.GetSceneMgr(), caelumSystem.GetCaelumGroundNode());
                    for (int i = 0; i < node.Nodes.Count; i++)
                    {
                        this.ParseNode(caelumSystem, node.Nodes[i]);
                    }

                    break;

                default:
                    if (node.Name.StartsWith("cloud_layer"))
                    {
                        this.ParseCloudLayer(caelumSystem, node.Values);
                    }
                    else
                    {
                        LogManager.Singleton.LogMessage("CaelumSharp import error: Unknown component \"" + node.Name + "\"");
                    }

                    break;
            }
        }

        private void ParseSystem(CaelumSystem caelumSystem, ScriptNode script)
        {
            this.ParseValue(caelumSystem, this.PropertyInfoSystem, script.Values);
            for (int i = 0; i < script.Nodes.Count; i++)
            {
                this.ParseNode(caelumSystem, script.Nodes[i]);
            }
        }

        private void ParseValue(object component, Dictionary<string, PropertyInfo> prop, Dictionary<string, string[]> values)
        {
            foreach (KeyValuePair<string, string[]> kvp in values)
            {
                if (prop.ContainsKey(kvp.Key))
                {
                    PropertyInfo pi = prop[kvp.Key];

                    if (pi.PropertyType == typeof(bool))
                    {
                        // bool
                        if (kvp.Value.Length == 1)
                        {
                            switch (kvp.Value[0].ToLower())
                            {
                                case "yes":
                                case "on":
                                case "true":
                                    pi.SetValue(component, true, null);
                                    break;

                                case "no":
                                case "off":
                                case "false":
                                    pi.SetValue(component, false, null);
                                    break;
                            }
                        }
                        else
                        {
                            this.LogArgumentCountMismatch(kvp.Key, kvp.Value.Length, 1);
                        }
                    }
                    else if (pi.PropertyType.IsPrimitive || pi.PropertyType == typeof(string))
                    {
                        // Byte, SByte, Int16, UInt16, Int32, UInt32, Int64, UInt64, Char, Double, Single and String
                        if (kvp.Value.Length == 1)
                        {
                            object o = Convert.ChangeType(kvp.Value[0], pi.PropertyType, CultureInfo.InvariantCulture);

                            pi.SetValue(component, o, null);
                        }
                        else
                        {
                            this.LogArgumentCountMismatch(kvp.Key, kvp.Value.Length, 1);
                        }
                    }
                    else if (pi.PropertyType == typeof(ColourValue))
                    {
                        // ColourValue
                        if (kvp.Value.Length == 3 || kvp.Value.Length == 4)
                        {
                            ColourValue cs = new ColourValue(
                                float.Parse(kvp.Value[0], CultureInfo.InvariantCulture),
                                float.Parse(kvp.Value[1], CultureInfo.InvariantCulture),
                                float.Parse(kvp.Value[2], CultureInfo.InvariantCulture));

                            if (kvp.Value.Length == 4)
                            {
                                cs.a = float.Parse(kvp.Value[3], CultureInfo.InvariantCulture);
                            }

                            pi.SetValue(component, cs, null);
                        }
                        else
                        {
                            this.LogArgumentCountMismatch(kvp.Key, kvp.Value.Length, 3, 4);
                        }
                    }
                    else if (pi.PropertyType == typeof(Vector3))
                    {
                        // Vector3
                        if (kvp.Value.Length == 3)
                        {
                            Vector3 v3 = new Vector3(
                                float.Parse(kvp.Value[0], CultureInfo.InvariantCulture),
                                float.Parse(kvp.Value[1], CultureInfo.InvariantCulture),
                                float.Parse(kvp.Value[2], CultureInfo.InvariantCulture));

                            pi.SetValue(component, v3, null);
                        }
                        else
                        {
                            this.LogArgumentCountMismatch(kvp.Key, kvp.Value.Length, 3);
                        }
                    }
                    else if (pi.PropertyType == typeof(Vector2))
                    {
                        // Vector2
                        if (kvp.Value.Length == 2)
                        {
                            Vector2 v2 = new Vector2(
                                float.Parse(kvp.Value[0], CultureInfo.InvariantCulture),
                                float.Parse(kvp.Value[1], CultureInfo.InvariantCulture));

                            pi.SetValue(component, v2, null);
                        }
                        else
                        {
                            this.LogArgumentCountMismatch(kvp.Key, kvp.Value.Length, 2);
                        }
                    }
                    else if (pi.PropertyType == typeof(Degree))
                    {
                        // Degree
                        if (kvp.Value.Length == 1)
                        {
                            Degree d = new Degree(float.Parse(kvp.Value[0], CultureInfo.InvariantCulture));

                            pi.SetValue(component, d, null);
                        }
                        else if (kvp.Value.Length == 3)
                        {
                            Degree d = new Degree(
                                float.Parse(kvp.Value[0], CultureInfo.InvariantCulture)
                                + (float.Parse(kvp.Value[1], CultureInfo.InvariantCulture) / 60)
                                + (float.Parse(kvp.Value[2], CultureInfo.InvariantCulture) / 3600));

                            pi.SetValue(component, d, null);
                        }
                        else
                        {
                            this.LogArgumentCountMismatch(kvp.Key, kvp.Value.Length, 1, 3);
                        }
                    }
                }
                else
                {
                    LogManager.Singleton.LogMessage("CaelumSharp import error: Unknown property \"" + kvp.Key + "\"");
                }
            }
        }

        private void ProcessScript(string script)
        {
            this.scriptAbstractDictionary = new ScriptNodeCollection();

            string title, content;
            while (this.CatchAllGroups(ref script, out title, out content))
            {
                // only read caelum_sky_system
                if (title.Contains("caelum_sky_system"))
                {
                    ScriptNode node = this.ConvertToNode(content);
                    node.Name = this.GetNameFromTitle(title);

                    // check inheritence
                    if (title.Contains(":"))
                    {
                        string inheritancename = this.GetInheritenceNameFromTitle(title);
                        ScriptNode mergeto = new ScriptNode();

                        if (this.scriptAbstractDictionary.Contains(inheritancename))
                        {
                            mergeto = this.scriptAbstractDictionary[inheritancename];
                        }
                        else if (this.scriptDictionary.Contains(inheritancename))
                        {
                            mergeto = this.scriptDictionary[inheritancename];
                        }
                        else
                        {
                            // script wasn't defined
                            LogManager.Singleton.LogMessage("CaelumSharp import error: Base script \"" + inheritancename + "\" for script \"" + node.Name + "\" isn't defined.");
                            continue;
                        }

                        node = this.MergeNodes(node, mergeto);
                    }

                    if (title.Contains("abstract"))
                    {
                        if (!this.scriptAbstractDictionary.Contains(node.Name))
                        {
                            this.scriptAbstractDictionary.Add(node);
                        }
                        else
                        {
                            LogManager.Singleton.LogMessage("CaelumSharp import error: Abstract script \"" + node.Name + "\" is already defined.");
                        }
                    }
                    else
                    {
                        if (!this.scriptAbstractDictionary.Contains(node.Name))
                        {
                            this.scriptDictionary.Add(node);
                        }
                        else
                        {
                            LogManager.Singleton.LogMessage("CaelumSharp import error: Script \"" + node.Name + "\" is already defined.");
                        }
                    }
                }
            }
        }

        #endregion Private Methods

        #endregion Methods

        #region Nested Types

        private class ScriptNode : ICloneable
        {
            #region Constructors

            public ScriptNode()
            {
            }

            #endregion Constructors

            #region Properties

            #region Public Properties

            public string Name
            {
                get; set;
            }

            public ScriptNodeCollection Nodes
            {
                get; set;
            }

            public Dictionary<string, string[]> Values
            {
                get; set;
            }

            #endregion Public Properties

            #endregion Properties

            #region Methods

            #region Public Methods

            public object Clone()
            {
                ScriptNode sn = new ScriptNode();
                sn.Name = this.Name;

                if (this.Nodes != null)
                {
                    sn.Nodes = new ScriptNodeCollection();
                    foreach (ScriptNode n in this.Nodes)
                    {
                        sn.Nodes.Add((ScriptNode)n.Clone());
                    }
                }

                if (this.Values != null)
                {
                    sn.Values = new Dictionary<string, string[]>();
                    foreach (KeyValuePair<string, string[]> kvp in this.Values)
                    {
                        sn.Values.Add(kvp.Key, kvp.Value);
                    }
                }

                return sn;
            }

            #endregion Public Methods

            #endregion Methods
        }

        private class ScriptNodeCollection : KeyedCollection<string, ScriptNode>
        {
            #region Methods

            #region Protected Methods

            protected override string GetKeyForItem(ScriptNode item)
            {
                return item.Name;
            }

            #endregion Protected Methods

            #endregion Methods
        }

        #endregion Nested Types
    }
}