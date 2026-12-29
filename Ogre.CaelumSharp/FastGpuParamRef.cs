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

    public class FastGpuParamRef
    {
        #region Fields

        private const ulong InvalidPhysicalIndex = 0xFFFFFFFF;

        private ulong physicalIndex;

        #endregion Fields

        #region Constructors

        public FastGpuParamRef()
        {
            this.physicalIndex = InvalidPhysicalIndex;
        }

        public FastGpuParamRef(GpuProgramParametersSharedPtr paramsPtr, string name)
        {
            this.Bind(paramsPtr, name);
        }

        #endregion Constructors

        #region Properties

        #region Public Properties

        public bool IsBound
        {
            get
            {
                return this.physicalIndex != InvalidPhysicalIndex;
            }
        }

        #endregion Public Properties

        #endregion Properties

        #region Methods

        #region Public Methods

        public void Bind(GpuProgramParametersSharedPtr param, string name)
        {
            this.Bind(param, name, false);
        }

        public void Bind(GpuProgramParametersSharedPtr param, string name, bool throwIfNotFound)
        {
            if (param != null)
            {
                GpuConstantDefinition_NativePtr def = param._findNamedConstantDefinition(name, throwIfNotFound);
                if (!def.IsNull)
                {
                    this.physicalIndex = def.physicalIndex;
                    return;
                }
                else
                {
                    this.physicalIndex = InvalidPhysicalIndex;
                }
            }
        }

        public void Set(GpuProgramParametersSharedPtr param, int val)
        {
            if (this.IsBound)
            {
                param._writeRawConstant((uint)this.physicalIndex, val);
            }
        }

        public void Set(GpuProgramParametersSharedPtr param, float val)
        {
            if (this.IsBound)
            {
                param._writeRawConstant((uint)this.physicalIndex, val);
            }
        }

        public void Set(GpuProgramParametersSharedPtr param, Vector3 val)
        {
            if (this.IsBound)
            {
                param._writeRawConstant((uint)this.physicalIndex, val);
            }
        }

        public void Set(GpuProgramParametersSharedPtr param, Vector4 val)
        {
            if (this.IsBound)
            {
                param._writeRawConstant((uint)this.physicalIndex, val);
            }
        }

        public unsafe void Set(GpuProgramParametersSharedPtr param, Matrix4 val)
        {
            if (this.IsBound)
            {
                var value = val.value;
                 
                    param._writeRawConstant((uint)this.physicalIndex, &value, 16);
                
            }
        }

        public void Set(GpuProgramParametersSharedPtr param, ColourValue val)
        {
            if (this.IsBound)
            {
                param._writeRawConstant((uint)this.physicalIndex, val);
            }
        }

        public void Unbind()
        {
            this.physicalIndex = InvalidPhysicalIndex;
        }

        #endregion Public Methods

        #endregion Methods
    }
}