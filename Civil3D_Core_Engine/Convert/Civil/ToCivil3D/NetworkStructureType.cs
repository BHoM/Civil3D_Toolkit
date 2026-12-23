/*
 * This file is part of the Buildings and Habitats object Model (BHoM)
 * Copyright (c) 2015 - 2026, the respective contributors. All rights reserved.
 *
 * Each contributor holds copyright over their respective contributions.
 * The project versioning (Git) records all such contribution source information.
 *                                           
 *                                                                              
 * The BHoM is free software: you can redistribute it and/or modify         
 * it under the terms of the GNU Lesser General Public License as published by  
 * the Free Software Foundation, either version 3.0 of the License, or          
 * (at your option) any later version.                                          
 *                                                                              
 * The BHoM is distributed in the hope that it will be useful,              
 * but WITHOUT ANY WARRANTY; without even the implied warranty of               
 * MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the                 
 * GNU Lesser General Public License for more details.                          
 *                                                                            
 * You should have received a copy of the GNU Lesser General Public License     
 * along with this code. If not, see <https://www.gnu.org/licenses/lgpl-3.0.html>.      
 */

using BHC = BH.oM.Adapters.Civil3D.Elements;
using BH.oM.Base.Attributes;

using ADC = Autodesk.Civil.DatabaseServices;

using System.ComponentModel;

namespace BH.Civil3D.Engine.Core
{
    public static partial class Convert
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Converts a BH.oM.Adapters.Civil3D.Elements.NetworkStructureType to the Civil 3D structure type.")]
        [Input("structureType", "The BH.oM.Adapters.Civil3D.Elements.NetworkStructureType to convert.")]
        [Output("structureType", "The matching Civil 3D structure type.")]
        public static ADC.PipeNetworkStructureType ToCivil3D(this BHC.NetworkStructureType structureType)
        {
            switch (structureType)
            {
                case BHC.NetworkStructureType.Manhole:
                    return ADC.PipeNetworkStructureType.Manhole;
                case BHC.NetworkStructureType.GrateInlet:
                    return ADC.PipeNetworkStructureType.GrateInlet;
                case BHC.NetworkStructureType.KerbInlet:
                    return ADC.PipeNetworkStructureType.CurbInlet;
                case BHC.NetworkStructureType.CombinationInlet:
                    return ADC.PipeNetworkStructureType.CombinationInlet;
                case BHC.NetworkStructureType.Outfall:
                    return ADC.PipeNetworkStructureType.Outfall;
                default:
                    return ADC.PipeNetworkStructureType.UndefinedType;
            }
        }

        /***************************************************/
    }
}
