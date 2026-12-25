using System.Globalization;
using System.Linq;
using IxMilia.Dxf.Blocks;
using IxMilia.Dxf.Entities;
using Xunit;

namespace IxMilia.Dxf.Test
{
    public class MiscTests : AbstractDxfTests
    {
        [Fact]
        public void NoDimStyleDifferenceGeneratesNullXData()
        {
            var primary = new DxfDimStyle();
            var modified = new DxfDimStyle();
            var xdata = DxfDimStyle.GenerateStyleDifferenceAsXData(primary, modified);
            Assert.Null(xdata);
        }

        [Fact]
        public void DimStyleDifferenceXDataHasWellKnownName()
        {
            var primary = new DxfDimStyle();
            var modified = new DxfDimStyle()
            {
                DimensionUnitToleranceDecimalPlaces = (short)(primary.DimensionUnitToleranceDecimalPlaces + 1)
            };

            var items = DxfDimStyle.GenerateStyleDifferenceAsXData(primary, modified);
            Assert.NotNull(items);
            Assert.Equal("DSTYLE", ((DxfXDataString)items.First()).Value);
        }

        [Fact]
        public void DimStyleDifferenceXDataOnSinglePropertyDifference()
        {
            var primary = new DxfDimStyle();
            var modified = new DxfDimStyle()
            {
                DimensionUnitToleranceDecimalPlaces = (short)(primary.DimensionUnitToleranceDecimalPlaces + 1)
            };

            var diffItems = DxfDimStyle.GenerateStyleDifferenceAsXData(primary, modified);
            Assert.NotNull(diffItems);
            Assert.Equal(2, diffItems.Count);

            Assert.Equal("DSTYLE", ((DxfXDataString)diffItems[0]).Value);

            var list = (DxfXDataItemList)diffItems[1];
            Assert.Equal(2, list.Items.Count);
            Assert.Equal(271, ((DxfXDataInteger)list.Items[0]).Value);
            Assert.Equal(modified.DimensionUnitToleranceDecimalPlaces, ((DxfXDataInteger)list.Items[1]).Value);
        }

        [Fact]
        public void DimStyleDifferenceXDataOnMultiplePropertyDifferences()
        {
            var primary = new DxfDimStyle();
            var modified = new DxfDimStyle()
            {
                DimensioningSuffix = "non-standard-suffix",
                DimensionUnitToleranceDecimalPlaces = (short)(primary.DimensionUnitToleranceDecimalPlaces + 1)
            };

            var diffItems = DxfDimStyle.GenerateStyleDifferenceAsXData(primary, modified);
            Assert.NotNull(diffItems);
            Assert.Equal(2, diffItems.Count);

            Assert.Equal("DSTYLE", ((DxfXDataString)diffItems[0]).Value);

            var list = (DxfXDataItemList)diffItems[1];
            Assert.Equal(4, list.Items.Count);

            Assert.Equal(3, ((DxfXDataInteger)list.Items[0]).Value);
            Assert.Equal("non-standard-suffix", ((DxfXDataString)list.Items[1]).Value);

            Assert.Equal(271, ((DxfXDataInteger)list.Items[2]).Value);
            Assert.Equal(modified.DimensionUnitToleranceDecimalPlaces, ((DxfXDataInteger)list.Items[3]).Value);
        }

        [Fact]
        public void DimStyleDiffernceAfterClone()
        {
            var primary = new DxfDimStyle();
            var secondary = primary.Clone();
            secondary.DimensionUnitToleranceDecimalPlaces = 5;

            var diffItems = DxfDimStyle.GenerateStyleDifferenceAsXData(primary, secondary);
            Assert.NotNull(diffItems);
            Assert.Equal(2, diffItems.Count);

            Assert.Equal("DSTYLE", ((DxfXDataString)diffItems[0]).Value);

            var list = (DxfXDataItemList)diffItems[1];
            Assert.Equal(2, list.Items.Count);
            Assert.Equal(271, ((DxfXDataInteger)list.Items[0]).Value);
            Assert.Equal(5, ((DxfXDataInteger)list.Items[1]).Value);
        }

        [Fact]
        public void DimStyleFromCustomXData()
        {
            var primary = new DxfDimStyle();
            var secondary = new DxfDimStyle()
            {
                DimensionUnitToleranceDecimalPlaces = 5
            };

            // sanity check that the values are different
            Assert.NotEqual(primary.DimensionUnitToleranceDecimalPlaces, secondary.DimensionUnitToleranceDecimalPlaces);

            // rebuild dim style from primary with xdata difference; result should equal secondary
            var xdata = DxfDimStyle.GenerateStyleDifferenceAsXData(primary, secondary);
            Assert.NotNull(xdata);
            Assert.True(primary.TryGetStyleFromXDataDifference(xdata, out var reBuiltStyle));
            AssertEquivalent(secondary, reBuiltStyle);
        }

        [Fact]
        public void DimStyleGetVariable()
        {
            var style = new DxfDimStyle()
            {
                DimensionUnitToleranceDecimalPlaces = 5
            };
            Assert.Equal((short)5, style.GetVariable("DIMDEC"));
        }

        [Fact]
        public void DimStyleSetVariable()
        {
            var style = new DxfDimStyle();
            Assert.NotEqual(5, style.DimensionUnitToleranceDecimalPlaces);
            style.SetVariable("DIMDEC", (short)5);
            Assert.Equal(5, style.DimensionUnitToleranceDecimalPlaces);
        }

        [Fact]
        public void DimStyleVariablesAreCaseInsensitiveWithTurkishCulture()
        {
            var existingCulture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
                var style = new DxfDimStyle();
                style.SetVariable("dimpost", "abc");
                Assert.Equal("abc", style.DimensioningSuffix);
                Assert.Equal("abc", style.GetVariable("dimpost"));
            }
            finally
            {
                CultureInfo.CurrentCulture = existingCulture;
            }
        }

        [Fact]
        public void GetInsertEntitiesWhenAddedToFile()
        {
            var line = new DxfLine(new DxfPoint(0.0, 0.0, 0.0), new DxfPoint(1.0, 1.0, 0.0));

            var block = new DxfBlock("some-block");
            block.Entities.Add(line);

            var insert = new DxfInsert();
            insert.Name = "some-block";

            var file = new DxfFile();
            file.Blocks.Add(block);

            // no entities because it's not yet part of the file
            Assert.Empty(insert.Entities);

            file.Entities.Add(insert);

            // and now that it's in the file the entities can be found
            var foundEntity = insert.Entities.Single();
            Assert.Same(line, foundEntity);
        }

        [Fact]
        public void InsertWithNonMatchingNameReturnsNoEntities()
        {
            // similar to the above test except that the entity is added to the block _after_ the name binding
            var block = new DxfBlock("some-block");

            var insert = new DxfInsert();
            insert.Name = "some-other-block";

            var file = new DxfFile();
            file.Blocks.Add(block);
            file.Entities.Add(insert);

            // no entities because the block names differ
            Assert.Empty(insert.Entities);
        }

        [Theory]
        [InlineData(0x01, "1")]
        [InlineData(0xABCD, "ABCD")]
        [InlineData(0xABCDABCDABCDABCD, "ABCDABCDABCDABCD")]
        public void HandleStringConversions(ulong ulongValue, string stringValue)
        {
            // parsing
            Assert.Equal(stringValue, DxfCommonConverters.HandleString(new DxfHandle(ulongValue)));

            // display
            Assert.Equal(new DxfHandle(ulongValue), DxfCommonConverters.HandleString(stringValue));
        }

        [Fact]
        public void BreakLwPolylineIntoSimpleEntitiesPreservesCommonEntityProperties()
        {
            var poly = new DxfLwPolyline(new[]
            {
                new DxfLwPolylineVertex() { X = 0.0, Y = 0.0 },
                new DxfLwPolylineVertex() { X = 1.0, Y = 1.0 },
            })
            {
                Layer = "some-layer"
            };
            var simple = poly.AsSimpleEntities().First();
            Assert.Equal(poly.Layer, simple.Layer);
        }

        [Fact]
        public void BreakPolylineIntoSimpleEntitiesPreservesCommonEntityProperties()
        {
            var poly = new DxfPolyline(new[]
            {
                new DxfVertex(new DxfPoint(0.0, 0.0, 0.0)),
                new DxfVertex(new DxfPoint(1.0, 1.0, 0.0)),
            })
            {
                Layer = "some-layer"
            };
            var simple = poly.AsSimpleEntities().First();
            Assert.Equal(poly.Layer, simple.Layer);
        }

        [Theory]
        [InlineData("en-US")]
        [InlineData("de-DE")]
        public void PointAndVectorStringValuesAreConsistentAcrossCultures(string culture)
        {
            var existingCulture = CultureInfo.CurrentCulture;
            try
            {
                var point = new DxfPoint(1.5, 2.5, 3.5);
                var vector = new DxfVector(4.5, 5.5, 6.5);

                CultureInfo.CurrentCulture = new CultureInfo(culture);
                Assert.Equal("(1.5,2.5,3.5)", point.ToString());
                Assert.Equal("(4.5,5.5,6.5)", vector.ToString());
            }
            finally
            {
                CultureInfo.CurrentCulture = existingCulture;
            }
        }

        [Theory]
        [InlineData(0b01010101_01010101_01010101_01010101, 0, 0b11111111, 0b01010101_01010101_01010101_11111111)] // set byte 0 to 1
        [InlineData(0b01010101_01010101_01010101_01010101, 0, 0b00000000, 0b01010101_01010101_01010101_00000000)] // set byte 0 to 0
        [InlineData(0b01010101_01010101_01010101_01010101, 1, 0b11111111, 0b01010101_01010101_11111111_01010101)] // set byte 1 to 1
        [InlineData(0b01010101_01010101_01010101_01010101, 2, 0b11111111, 0b01010101_11111111_01010101_01010101)] // set byte 2 to 1
        [InlineData(0b01010101_01010101_01010101_01010101, 3, 0b11111111, unchecked((int)0b11111111_01010101_01010101_01010101))] // set byte 3 to 1
        public void WithByteTests(int originalValue, int byteToSet, byte newByte, int expectedValue)
        {
            var actualValue = DxfHelpers.WithByte(originalValue, byteToSet, newByte);
            Assert.True(actualValue == expectedValue, $"Expected {expectedValue:X}, but got {actualValue:X}");
        }
    }
}
