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
using BH.oM.Spatial.ShapeProfiles;

using Autodesk.AutoCAD.DatabaseServices;
using ADC = Autodesk.Civil.DatabaseServices;

using System.ComponentModel;

namespace BH.Civil3D.Engine.Core
{
    public static partial class Convert
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Converts a Civil 3D pipe network Structure to BH.oM.Adapters.Civil3D.Elements.NetworkStructure, in drawing units.")]
        [Input("c3dStructure", "A Civil 3D Structure to convert.")]
        [Input("transaction", "Open transaction, used to look up the names of the structure's part family and size.")]
        [Output("structure", "The converted BH.oM.Adapters.Civil3D.Elements.NetworkStructure.")]
        public static BHC.NetworkStructure FromCivil3D(this ADC.Structure c3dStructure, Transaction transaction)
        {
            if (c3dStructure == null || transaction == null)
            {
                BH.Engine.Base.Compute.RecordError("A structure and a transaction are needed to convert a Civil 3D structure.");
                return null;
            }

            BHC.NetworkStructure structure = new BHC.NetworkStructure
            {
                Name = c3dStructure.Name,
                Position = c3dStructure.Location.FromCivil3D(),
                SumpLevel = HasSump(c3dStructure) ? c3dStructure.SumpElevation : double.NaN,
                Orientation = c3dStructure.Rotation,
                Profile = StructureProfile(c3dStructure),
                StructureType = c3dStructure.StructureType.FromCivil3D(),
                PartFamily = PartFamilyName(c3dStructure, transaction),
                PartSize = PartSizeName(c3dStructure, transaction)
            };

            structure.Position.Z = c3dStructure.RimElevation;
            return structure;
        }


        /***************************************************/
        /**** Private Methods                           ****/
        /***************************************************/

        //Headwalls and null structures have no sump. Civil 3D still gives them a level, which can be above their rim.
        private static bool HasSump(ADC.Structure structure)
        {
            return structure.PartType != ADC.PartType.StructNull && structure.PartType != ADC.PartType.StructInletOutlet;
        }

        /***************************************************/

        //Outside shape in plan. Structures without walls, such as headwalls and null structures, have none.
        private static IProfile StructureProfile(ADC.Structure structure)
        {
            double wall = structure.WallThickness;
            if (!(wall > 0))
                return null;

            switch (structure.BoundingShape)
            {
                case ADC.BoundingShapeType.Cylinder:
                    return BH.Engine.Spatial.Create.TubeProfile(structure.DiameterOrWidth, wall);
                case ADC.BoundingShapeType.Box:
                    return BH.Engine.Spatial.Create.BoxProfile(structure.Length, structure.DiameterOrWidth, wall);
                default:
                    return null;
            }
        }

        /***************************************************/

        //Name in the parts list. A null structure loses its family when a pipe is connected to it, but keeps its size, which belongs to the family.
        private static string PartFamilyName(ADC.Part part, Transaction transaction)
        {
            ObjectId id = part.PartFamilyId;
            if (id.IsNull)
            {
                ObjectId sizeId = part.GetPartSizeId();
                if (!sizeId.IsNull && !sizeId.IsErased)
                    id = transaction.GetObject(sizeId, OpenMode.ForRead).OwnerId;
            }

            ADC.Styles.PartFamily family = id.IsNull || id.IsErased ? null : transaction.GetObject(id, OpenMode.ForRead) as ADC.Styles.PartFamily;
            return family?.Name ?? "";
        }

        /***************************************************/

        //Name in the parts list. Part.PartSizeName can differ from it, be an unevaluated formula, or throw for null structures,
        //so it is only used for the few parts, such as box culvert headwalls, that do not refer to a size in the parts list.
        private static string PartSizeName(ADC.Part part, Transaction transaction)
        {
            ObjectId id = part.GetPartSizeId();
            if (id.IsNull || id.IsErased)
                return part.PartType == ADC.PartType.StructNull ? "" : part.PartSizeName;

            return ((ADC.Styles.PartSize)transaction.GetObject(id, OpenMode.ForRead)).Name;
        }

        /***************************************************/
    }
}
