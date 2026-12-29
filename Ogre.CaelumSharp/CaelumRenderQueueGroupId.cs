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
    using System.Diagnostics;

    using Mogre;

    #region Enumerations

    public enum CaelumRenderQueueGroupId
    {
        StarField = Mogre.RenderQueueGroupID.RENDER_QUEUE_SKIES_EARLY + 0,
        MoonBackground = Mogre.RenderQueueGroupID.RENDER_QUEUE_SKIES_EARLY + 1,
        SkyDome = Mogre.RenderQueueGroupID.RENDER_QUEUE_SKIES_EARLY + 2,
        Moon = Mogre.RenderQueueGroupID.RENDER_QUEUE_SKIES_EARLY + 3,
        Sun = Mogre.RenderQueueGroupID.RENDER_QUEUE_SKIES_EARLY + 4,
        Clouds = Mogre.RenderQueueGroupID.RENDER_QUEUE_SKIES_EARLY + 5,
        GroundFog = Mogre.RenderQueueGroupID.RENDER_QUEUE_SKIES_EARLY + 6,
    }

    #endregion Enumerations
}