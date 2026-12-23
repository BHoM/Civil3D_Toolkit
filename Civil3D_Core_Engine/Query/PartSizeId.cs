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

using BH.oM.Base.Attributes;
using BH.oM.Geometry;
using BH.oM.Spatial.ShapeProfiles;

using Autodesk.AutoCAD.DatabaseServices;
using ADC = Autodesk.Civil.DatabaseServices;
using Autodesk.Civil.DatabaseServices.Styles;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace BH.Civil3D.Engine.Core
{
    public static partial class Query
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Finds a part size in a part family by its name. If there is no such name, a pipe size with the same internal size as the profile is used instead, with a warning if a name was given. " +
                     "Records an error with the names available if there is no match.")]
        [Input("family", "Part family to search.")]
        [Input("name", "Name of the part size. Upper and lower case are treated as the same.")]
        [Input("profile", "Profile of the pipe, in drawing units. Not used for structures.")]
        [Input("toSI", "Factor that converts drawing units to metres.")]
        [Input("transaction", "Open transaction, used to open the part sizes.")]
        [Output("id", "Id of the part size, or a null id if there is no match.")]
        public static ObjectId PartSizeId(this PartFamily family, string name, IProfile profile, double toSI, Transaction transaction)
        {
            if (family == null || transaction == null)
            {
                BH.Engine.Base.Compute.RecordError("A part family and a transaction are needed to find a part size.");
                return ObjectId.Null;
            }

            List<PartSize> sizes = Enumerable.Range(0, family.PartSizeCount).Select(x => (PartSize)transaction.GetObject(family[x], OpenMode.ForRead)).ToList();

            PartSize size = sizes.FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase));
            if (size != null)
                return size.ObjectId;

            if (family.Domain == ADC.DomainType.Pipe)
                size = sizes.FirstOrDefault(x => HasBoreOf(x, profile, toSI));

            if (size == null)
            {
                string problem = string.IsNullOrWhiteSpace(name) ? $"A part of family '{family.Name}' has no PartSize." : $"There is no size '{name}' in part family '{family.Name}'.";
                BH.Engine.Base.Compute.RecordError($"{problem} The sizes in the family are: {string.Join(", ", sizes.Take(30).Select(x => x.Name))}{(sizes.Count > 30 ? "..." : "")}.");
                return ObjectId.Null;
            }

            if (!string.IsNullOrWhiteSpace(name))
                BH.Engine.Base.Compute.RecordWarning($"There is no size '{name}' in part family '{family.Name}', so '{size.Name}' was used, which has the same internal size.");

            return size.ObjectId;
        }


        /***************************************************/
        /**** Private Methods                           ****/
        /***************************************************/

        //Whether the internal size in the parts list is within 1 mm of the profile's.
        private static bool HasBoreOf(PartSize size, IProfile profile, double toSI)
        {
            switch (profile)
            {
                case TubeProfile tube:
                    return Math.Abs(SizeInMetres(size, ADC.PartContextType.PipeInnerDiameter) - (tube.Diameter - 2 * tube.Thickness) * toSI) <= Tolerance.MacroDistance;
                case BoxProfile box:
                    return Math.Abs(SizeInMetres(size, ADC.PartContextType.PipeInnerWidth) - (box.Width - 2 * box.Thickness) * toSI) <= Tolerance.MacroDistance
                        && Math.Abs(SizeInMetres(size, ADC.PartContextType.PipeInnerHeight) - (box.Height - 2 * box.Thickness) * toSI) <= Tolerance.MacroDistance;
                default:
                    return false;
            }
        }

        /***************************************************/

        //Sizes in a parts list are in the units of the part catalogue, not of the drawing. NaN if the part does not have the size.
        private static double SizeInMetres(PartSize size, ADC.PartContextType context)
        {
            ADC.PartDataField field = size.SizeDataRecord.GetAllDataFields().FirstOrDefault(x => x.Context == context);
            if (field == null)
                return double.NaN;

            double value = System.Convert.ToDouble(field.Value);
            switch (field.Units?.ToLower())
            {
                case "mm":
                    return BH.Engine.Units.Convert.FromMillimetre(value);
                case "cm":
                    return BH.Engine.Units.Convert.FromCentimetre(value);
                case "m":
                    return value;
                case "in":
                case "inch":
                    return BH.Engine.Units.Convert.FromInch(value);
                case "ft":
                case "foot":
                    return BH.Engine.Units.Convert.FromFoot(value);
                default:
                    return double.NaN;
            }
        }

        /***************************************************/
    }
}
