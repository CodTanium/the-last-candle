using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TypeO.EditorTools
{
    /// <summary>
    /// The four portals round the great candle with their sacrificial stones, coins and neon lines, and the surfaces of the newer Blender pieces
    /// (tools/blender/portals.py, fortress.py, homeware.py). One row of the table = one kind of surface.
    /// </summary>
    public static partial class CryptBuilder
    {
        static readonly string[] PieceRooms = { "Remodel/Pieces", "Castle", "Railway", "Jungle", "Submarine", "Ruins", "Portals", "Fortress", "Home", "Reaper", "Farm", "Balloon", "Realm" };
        /// <summary>Finds a piece in the folders of the own Blender models.</summary>
        static string Piece(string id) => PieceRooms.Select(f => $"Assets/Game/Models/{f}/{id}.fbx").FirstOrDefault(File.Exists) ?? Ruins + id + ".fbx";

        // dark tint, light tint, photo, photos per metre, moss, smooth, metal, glow, leaf
        static readonly Dictionary<string, (float[] a, float[] b, string photo, float scale, float moss, float smooth, float metal, float glow, bool leaf)> Looks = new Dictionary<string, (float[], float[], string, float, float, float, float, float, bool)>
        {
            // the farmland and the airship (tools/blender/farm.py, balloon.py)
            ["Soil"] = (F(.27f, .165f, .09f), F(.50f, .33f, .19f), null, 1f, 0, .05f, 0, 0f, false), ["Wheat"] = (F(.66f, .47f, .15f), F(.95f, .76f, .34f), null, 1f, 0, .15f, 0, 0f, true), ["Orange"] = (F(.72f, .25f, .04f), F(.95f, .45f, .10f), null, 1f, 0, .4f, 0, 0f, false),
            ["Green"] = (F(.10f, .27f, .05f), F(.32f, .52f, .14f), null, 1f, 0, .25f, 0, 0f, true), ["Pale"] = (F(.42f, .58f, .26f), F(.72f, .82f, .5f), null, 1f, 0, .3f, 0, 0f, true), ["Berry"] = (F(.55f, .02f, .04f), F(.92f, .12f, .10f), null, 1f, 0, .6f, 0, 0f, false),
            ["Grape"] = (F(.13f, .04f, .25f), F(.38f, .16f, .52f), null, 1f, 0, .6f, 0, 0f, false), ["Petal"] = (F(.95f, .6f, .05f), F(1f, .82f, .2f), null, 1f, 0, .2f, 0, 0f, true), ["MoonGlow"] = (F(.35f, .7f, 1f), F(.75f, .95f, 1f), null, 1f, 0, 0f, 0, 1.6f, false),
            ["EmberGlow"] = (F(1f, .25f, .04f), F(1f, .55f, .15f), null, 1f, 0, 0f, 0, 1.6f, false), ["StarGlow"] = (F(1f, .75f, .25f), F(1f, .95f, .6f), null, 1f, 0, 0f, 0, 1.8f, false), ["Frost"] = (F(.5f, .75f, .9f), F(.85f, .97f, 1f), null, 1f, 0, .7f, 0, .15f, false),
            ["RoofRed"] = (F(.42f, .12f, .06f), F(.66f, .24f, .12f), "Rock030", .8f, 0, .3f, 0, 0f, false), ["Plaster"] = (F(.78f, .70f, .56f), F(.98f, .92f, .78f), null, 1f, 0, .05f, 0, 0f, false), ["GlassMoon"] = (F(.34f, .48f, .60f), F(.66f, .82f, .92f), null, 1f, 0, .85f, 0, .16f, false),
            ["Dough"] = (F(.62f, .36f, .14f), F(.92f, .66f, .34f), null, 1f, 0, .15f, 0, 0f, false), ["Broth"] = (F(.50f, .16f, .04f), F(.80f, .36f, .10f), null, 1f, 0, .7f, 0, 0f, false), ["Ice"] = (F(.55f, .80f, .95f), F(.92f, .99f, 1f), null, 1f, 0, .8f, 0, .1f, false),
            ["Wine"] = (F(.20f, .02f, .08f), F(.45f, .06f, .16f), null, 1f, 0, .8f, 0, 0f, false), ["Milk"] = (F(.55f, .70f, .95f), F(.85f, .93f, 1f), null, 1f, 0, .7f, 0, .3f, false), ["Pale2"] = (F(.45f, .60f, .20f), F(.70f, .80f, .38f), null, 1f, 0, .8f, 0, 0f, false),
            ["SkyBlue"] = (F(.05f, .20f, .46f), F(.16f, .42f, .74f), null, 1f, 0, .35f, 0, 0f, false), ["Cream"] = (F(.80f, .72f, .55f), F(1f, .96f, .84f), null, 1f, 0, .3f, 0, 0f, false), ["Swan"] = (F(.82f, .82f, .80f), F(1f, 1f, .98f), null, 1f, 0, .45f, 0, 0f, false),
            ["Ivy"] = (F(.05f, .13f, .035f), F(.2f, .33f, .08f), null, 1, 0, .35f, 0, 0, true), ["Moss"] = (F(.1f, .14f, .025f), F(.27f, .32f, .06f), null, 1, 0, .05f, 0, 0, true), ["Wax"] = (F(.62f, .52f, .36f), F(.86f, .77f, .58f), null, 1, 0, .55f, 0, 0, false),
            ["Gold"] = (F(.78f, .5f, .14f), F(1, .74f, .28f), null, 1, 0, .62f, .85f, 0, false), ["Marble"] = (F(.95f, 1.06f, 1.02f), F(1.5f, 1.56f, 1.45f), "Rock030", .3f, .45f, .45f, 0, 0, false), ["Coral"] = (F(.62f, .1f, .1f), F(.95f, .36f, .25f), null, 1, 0, .25f, 0, 0, false), ["CoralB"] = (F(.3f, .12f, .42f), F(.6f, .34f, .66f), null, 1, 0, .25f, 0, 0, false),
            ["Shell"] = (F(.62f, .3f, .28f), F(.98f, .87f, .76f), null, 1, 0, .6f, 0, 0, false), ["Bronze"] = (F(.2f, .33f, .26f), F(.62f, .4f, .18f), null, 1, 0, .5f, .6f, 0, false), ["Kelp"] = (F(.1f, .2f, .05f), F(.3f, .36f, .08f), null, 1, 0, .5f, 0, 0, true), ["Sand"] = (F(.78f, .56f, .34f), F(.95f, .73f, .47f), null, 1, 0, .08f, 0, 0, false),
            ["Sandstone"] = (F(1.15f, .8f, .5f), F(1.7f, 1.25f, .82f), "Rock030", .42f, 0, .1f, 0, 0, false), ["Straw"] = (F(.45f, .34f, .14f), F(.72f, .57f, .26f), null, 1, 0, .1f, 0, 0, true), ["Turquoise"] = (F(.03f, .3f, .34f), F(.1f, .55f, .55f), null, 1, 0, .7f, 0, 0, false), ["Basalt"] = (F(.3f, .34f, .46f), F(.62f, .68f, .88f), "Rock030", .5f, 0, .4f, 0, 0, false),
            ["Silver"] = (F(.5f, .54f, .62f), F(.9f, .93f, 1), null, 1, 0, .6f, .85f, 0, false), ["Crystal"] = (F(.16f, .06f, .62f), F(.5f, .52f, 1), null, 1, 0, .9f, 0, 1.1f, false),
            ["Steel"] = (F(.2f, .2f, .215f), F(.42f, .42f, .44f), null, 1, 0, .62f, .5f, 0, false), ["Copper"] = (F(.42f, .17f, .08f), F(.62f, .28f, .13f), null, 1, 0, .55f, .5f, 0, false), ["Bone"] = (F(.5f, .42f, .29f), F(.78f, .69f, .52f), null, 1, 0, .25f, 0, 0, false), ["Paper"] = (F(.55f, .43f, .26f), F(.8f, .68f, .46f), null, 1, 0, .08f, 0, 0, false),
            ["Slab"] = (F(.40f, .44f, .52f), F(.60f, .63f, .69f), "PavingStones126A", .22f, .12f, .46f, 0, 0, false), ["SlabWarm"] = (F(.46f, .42f, .37f), F(.68f, .63f, .55f), "PavingStones126A", .22f, .12f, .46f, 0, 0, false),
            ["Limestone"] = (F(.72f, .76f, .84f), F(1.3f, 1.32f, 1.36f), "Rock030", .32f, .35f, .2f, 0, 0, false), ["Ashlar"] = (F(.9f, .88f, .86f), F(1.5f, 1.46f, 1.38f), "Rock030", .4f, .3f, .24f, 0, 0, false), ["RoofBlue"] = (F(.10f, .2f, .42f), F(.26f, .44f, .74f), "Rock030", .8f, .12f, .42f, 0, 0, false),
            ["GlassBlue"] = (F(.05f, .28f, 1), F(.3f, .75f, 1), null, 1, 0, 0, 0, 1.5f, false), ["GlassRose"] = (F(1, .06f, .3f), F(1, .4f, .55f), null, 1, 0, 0, 0, 1.5f, false), ["GlassGold"] = (F(1, .42f, .08f), F(1, .78f, .36f), null, 1, 0, 0, 0, 1.6f, false), ["BannerBlue"] = (F(.03f, .06f, .24f), F(.08f, .16f, .46f), null, 1, 0, .1f, 0, 0, false),
            ["Hedge"] = (F(.04f, .13f, .04f), F(.17f, .32f, .08f), null, 1, 0, .15f, 0, 0, true), ["Rose"] = (F(.5f, .02f, .1f), F(.95f, .2f, .34f), null, 1, 0, .25f, 0, 0, true),
            ["JLeaf"] = (F(.02f, .12f, .045f), F(.13f, .37f, .08f), null, 1, 0, .42f, 0, 0, true), ["JLime"] = (F(.13f, .31f, .03f), F(.50f, .70f, .12f), null, 1, 0, .4f, 0, 0, true), ["JTeal"] = (F(.012f, .14f, .105f), F(.08f, .40f, .25f), null, 1, 0, .5f, 0, 0, true), ["JWine"] = (F(.14f, .02f, .09f), F(.50f, .10f, .24f), null, 1, 0, .45f, 0, 0, true),
            ["JPink"] = (F(.66f, .06f, .30f), F(1, .48f, .68f), null, 1, 0, .3f, 0, 0, true), ["JOrange"] = (F(.80f, .12f, .02f), F(1, .56f, .10f), null, 1, 0, .4f, 0, 0, true), ["JViolet"] = (F(.24f, .07f, .52f), F(.66f, .42f, .96f), null, 1, 0, .3f, 0, 0, true), ["JCream"] = (F(.72f, .58f, .30f), F(1, .95f, .78f), null, 1, 0, .3f, 0, 0, true),
            ["JBark"] = (F(.50f, .48f, .38f), F(1.02f, .95f, .74f), "Rock061", .55f, .75f, .22f, 0, 0, false), ["JPale"] = (F(.80f, .82f, .72f), F(1.40f, 1.38f, 1.14f), "Rock061", .5f, .55f, .2f, 0, 0, false), ["JRock"] = (F(.36f, .45f, .45f), F(.78f, .88f, .80f), "Rocks011", .3f, .9f, .5f, 0, 0, false), ["JStone"] = (F(.50f, .60f, .54f), F(1.04f, 1.10f, .92f), "Rock030", .4f, .95f, .3f, 0, 0, false), ["JMud"] = (F(.40f, .28f, .19f), F(.80f, .58f, .40f), "Rock030", .35f, .4f, .5f, 0, 0, false),
            ["JGlow"] = (F(0, .50f, .36f), F(.22f, 1, .66f), null, 1, 0, 0, 0, 1.5f, false), ["JGlyph"] = (F(.02f, .55f, .70f), F(.20f, .95f, 1), null, 1, 0, 0, 0, 1.2f, false), ["JNight"] = (F(.36f, .04f, .92f), F(1, .30f, .82f), null, 1, 0, 0, 0, 1.8f, false),
            ["Hull"] = (F(.15f, .20f, .20f), F(.43f, .23f, .13f), null, 1, .8f, .34f, .1f, 0, false), ["Primer"] = (F(.25f, .075f, .055f), F(.40f, .20f, .10f), null, 1, .8f, .3f, 0, 0, false), ["Rust"] = (F(.18f, .09f, .055f), F(.50f, .26f, .13f), null, 1, .7f, .16f, .05f, 0, false),
            ["SubWall"] = (F(.40f, .46f, .40f), F(.44f, .27f, .15f), null, 1, 0, .4f, 0, 0, false), ["SubDeck"] = (F(.16f, .18f, .175f), F(.36f, .21f, .12f), null, 1, 0, .42f, .15f, 0, false),
            ["GlowTube"] = (F(1, .26f, .03f), F(1, .60f, .18f), null, 1, 0, 0, 0, 1.7f, false), ["GlowTeal"] = (F(.03f, .55f, .50f), F(.25f, 1, .80f), null, 1, 0, 0, 0, 1.4f, false), ["GlassRed"] = (F(1, .05f, .03f), F(1, .22f, .10f), null, 1, 0, 0, 0, 1.8f, false), ["DeepWater"] = (F(.008f, .045f, .045f), F(.02f, .11f, .10f), null, 1, 0, .95f, 0, 0, false), ["EggSkin"] = (F(.20f, .27f, .11f), F(.58f, .62f, .30f), null, 1, 0, .86f, 0, 0, false),
            ["LAsh"] = (F(.17f, .165f, .17f), F(.56f, .55f, .53f), null, 1, 0, .05f, 0, 0, false), ["Enamel"] = (F(.018f, .05f, .16f), F(.045f, .11f, .30f), null, 1, 0, .84f, 0, 0, false), ["EnamelRed"] = (F(.24f, .012f, .02f), F(.40f, .035f, .04f), null, 1, 0, .82f, 0, 0, false), ["Coal"] = (F(.012f, .012f, .016f), F(.045f, .045f, .055f), null, 1, 0, .4f, 0, 0, false),
            ["Teal"] = (F(.02f, .26f, .28f), F(.06f, .44f, .43f), null, 1, 0, .08f, 0, 0, false), ["Saffron"] = (F(.68f, .30f, .03f), F(.90f, .50f, .10f), null, 1, 0, .08f, 0, 0, false), ["Plum"] = (F(.17f, .03f, .20f), F(.32f, .07f, .34f), null, 1, 0, .08f, 0, 0, false),
            ["CoMarble"] = (F(1.15f, 1.06f, .90f), F(1.75f, 1.62f, 1.38f), "Rock030", .34f, 0, .34f, 0, 0, false), ["CoStone"] = (F(1.20f, .98f, .72f), F(1.72f, 1.45f, 1.08f), "Rock030", .42f, 0, .12f, 0, 0, false), ["CoTrim"] = (F(1.25f, .74f, .48f), F(1.70f, 1.06f, .72f), "Rock030", .45f, 0, .16f, 0, 0, false),
            ["CoSand"] = (F(.86f, .64f, .40f), F(1.0f, .78f, .50f), null, 1, 0, .05f, 0, 0, false), ["CoBronze"] = (F(.30f, .17f, .07f), F(.72f, .45f, .18f), null, 1, 0, .5f, .55f, 0, false), ["CoRed"] = (F(.50f, .035f, .03f), F(.78f, .09f, .06f), null, 1, 0, .1f, 0, 0, false), ["CoPurple"] = (F(.30f, .04f, .34f), F(.50f, .10f, .52f), null, 1, 0, .15f, 0, 0, false),
            ["CoIron"] = (F(.10f, .085f, .075f), F(.24f, .19f, .15f), null, 1, 0, .32f, .3f, 0, false), ["Healing"] = (F(.02f, .55f, .50f), F(.25f, 1, .85f), null, 1, 0, 0, 0, 1.1f, false), ["Night"] = (F(.20f, .05f, .55f), F(.60f, .28f, 1), null, 1, 0, .9f, 0, 1.3f, false),
            ["Slate"] = (F(.42f, .46f, .52f), F(.78f, .82f, .88f), "Rock030", .7f, 0, .3f, 0, 0, false), ["Leather"] = (F(.16f, .075f, .035f), F(.3f, .15f, .07f), null, 1, 0, .3f, 0, 0, false), ["Linen"] = (F(.55f, .49f, .39f), F(.78f, .72f, .6f), null, 1, 0, .05f, 0, 0, false), ["ClothC"] = (F(.07f, .16f, .3f), F(.12f, .25f, .42f), null, 1, 0, .05f, 0, 0, false),
            ["ClothD"] = (F(.6f, .4f, .1f), F(.78f, .54f, .17f), null, 1, 0, .05f, 0, 0, false), ["Banner"] = (F(.3f, .018f, .02f), F(.46f, .035f, .03f), null, 1, 0, .08f, 0, 0, false), ["BannerGold"] = (F(.6f, .36f, .08f), F(.85f, .55f, .16f), null, 1, 0, .3f, 0, 0, false), ["Ember"] = (F(1, .13f, .02f), F(1, .42f, .08f), null, 1, 0, 0, 0, 2.6f, false),
            ["Ruby"] = (F(.75f, .015f, .03f), F(1, .09f, .07f), null, 1, 0, .95f, 0, .8f, false), ["Sapphire"] = (F(.02f, .1f, .8f), F(.1f, .4f, 1), null, 1, 0, .95f, 0, .8f, false), ["Emerald"] = (F(.01f, .45f, .12f), F(.1f, .85f, .3f), null, 1, 0, .95f, 0, .8f, false),
            ["Shroud"] = (F(.016f, .016f, .022f), F(.13f, .127f, .15f), null, 1, 0, .16f, 0, 0, false), ["Rope"] = (F(.2f, .14f, .08f), F(.5f, .38f, .22f), null, 1, 0, .1f, 0, 0, false), ["SealWax"] = (F(.26f, .015f, .012f), F(.6f, .05f, .03f), null, 1, 0, .6f, 0, 0, false), ["EyeGlow"] = (F(.1f, .75f, 1), F(.6f, .95f, 1), null, 1, 0, 0, 0, 3f, false),
            ["Apple"] = (F(.5f, .035f, .02f), F(.68f, .2f, .04f), null, 1, 0, .5f, 0, 0, false), ["Bread"] = (F(.42f, .2f, .06f), F(.66f, .38f, .15f), null, 1, 0, .15f, 0, 0, false), ["Cheese"] = (F(.8f, .5f, .1f), F(.9f, .66f, .22f), null, 1, 0, .3f, 0, 0, false), ["Mirror"] = (F(.3f, .36f, .42f), F(.45f, .52f, .58f), null, 1, 0, .97f, .9f, 0, false),
        };
        /// <summary>Close-up pictures (tools/remodel/surfaces.py): surface kind -> picture, pictures per metre, relief, light edges.</summary>
        static readonly Dictionary<string, (string pic, float scale, float relief, float edge)> Near = new Dictionary<string, (string, float, float, float)>
        {
            ["JLeaf"] = ("leaf", 1.2f, .5f, 0), ["JLime"] = ("leaf", 1.2f, .5f, 0), ["JTeal"] = ("leaf", 1.2f, .5f, 0), ["JWine"] = ("leaf", 1.2f, .5f, 0),
            ["Hull"] = ("iron", .9f, .7f, .7f), ["Primer"] = ("iron", .9f, .7f, .5f), ["Rust"] = ("iron", 1.3f, .9f, .5f), ["SubWall"] = ("iron", .7f, .45f, .8f), ["SubDeck"] = ("iron", 1.2f, .6f, .9f), ["EggSkin"] = ("leather", 1.4f, .6f, .3f),
            ["ClothA"] = ("cloth", 3f, .7f, 0), ["ClothB"] = ("cloth", 3f, .7f, 0), ["ClothC"] = ("cloth", 3f, .7f, 0), ["ClothD"] = ("cloth", 3f, .7f, 0), ["Linen"] = ("linen", 2.6f, .7f, 0), ["BannerBlue"] = ("velvet", 1.4f, .5f, 0), ["Banner"] = ("velvet", 1.4f, .5f, 0), ["BannerGold"] = ("cloth", 4f, .8f, 0), ["Teal"] = ("cloth", 3f, .6f, 0), ["Saffron"] = ("cloth", 3f, .6f, 0), ["Plum"] = ("velvet", 1.4f, .5f, 0), ["Shroud"] = ("linen", .8f, .7f, 0), ["Rope"] = ("straw", 3f, .8f, 0), ["Straw"] = ("straw", 2f, .6f, 0),
            ["Iron"] = ("iron", 1.6f, .7f, .7f), ["Steel"] = ("hammered", 2.2f, .35f, .8f), ["Silver"] = ("hammered", 2.4f, .35f, .6f), ["Gold"] = ("hammered", 2.6f, .4f, .6f), ["Copper"] = ("hammered", 2.2f, .5f, .6f), ["Bronze"] = ("iron", 1.4f, .6f, .7f), ["Mirror"] = ("polished", 1.5f, .1f, 0),
            ["Leather"] = ("leather", 2.6f, .6f, .6f), ["Clay"] = ("clay", 1.6f, .45f, .6f), ["Bone"] = ("bone", 1.8f, .6f, .4f), ["Wax"] = ("wax", 1.6f, .35f, 0), ["SealWax"] = ("wax", 2f, .3f, .3f), ["Paper"] = ("paper", 2f, .4f, .3f), ["Bread"] = ("crust", 3f, .6f, 0), ["Cheese"] = ("cheese", 4f, .6f, 0), ["Apple"] = ("fruit", 5f, .3f, 0),
            ["Coral"] = ("coral", 1.6f, .7f, .5f), ["CoralB"] = ("coral", 1.6f, .7f, .5f), ["Shell"] = ("shell", 1.6f, .5f, .4f), ["Turquoise"] = ("clay", 1.2f, .3f, .4f), ["Sand"] = ("sand", .7f, .5f, 0), ["Soil"] = ("sand", .9f, 1.1f, 0), ["CoSand"] = ("sand", .23f, .11f, 0), ["CoIron"] = ("iron", 1.4f, .7f, .8f), ["CoBronze"] = ("iron", 1.4f, .6f, .7f), ["CoRed"] = ("cloth", 3f, .7f, 0), ["CoPurple"] = ("velvet", 1.4f, .5f, 0), ["Leaf"] = ("leaf", 1.2f, .5f, 0), ["Ivy"] = ("leaf", 2f, .5f, 0), ["Kelp"] = ("leaf", 1.4f, .5f, 0), ["Moss"] = ("moss", 1.6f, .8f, 0),
        };
        /// <summary>Puts the close-up picture on a surface, or light worn edges on the ones with a photo.</summary>
        static void Closer(string n, Material m)
        {
            if (!Near.TryGetValue(n, out var k)) { if (n is "Stone" or "Trim" or "Floor" or "Marble" or "Sandstone" or "Basalt" or "Slate" or "Limestone" or "Ashlar" or "RoofBlue" or "CoMarble" or "CoStone" or "CoTrim") m.SetFloat("_Edge", 0.45f); else if (n == "Wood") m.SetFloat("_Edge", 0.55f); return; }
            const string dir = "Assets/Game/Models/Remodel/Surfaces/"; if (!File.Exists(dir + k.pic + "_Color.jpg")) return; m.SetTexture("_Map", Tex(dir + k.pic + "_Color.jpg")); m.SetTexture("_Nrm", Tex(dir + k.pic + "_Normal.jpg", true)); m.SetFloat("_Scale", k.scale); m.SetFloat("_Relief", k.relief); m.SetFloat("_Edge", k.edge); m.SetFloat("_Local", 1f);
        }
        static float[] F(params float[] v) => v;
        static bool Look(string n, Material m)
        {
            if (n is "Neon" or "Embers" or "Surface") return true; if (!Looks.TryGetValue(n, out var k)) return false; if (k.photo != null) { m.SetTexture("_Map", Tex(Photo(k.photo, "Color"))); m.SetTexture("_Nrm", Tex(Photo(k.photo, "NormalGL"), true)); }
            m.SetColor("_Tint", new Color(k.a[0], k.a[1], k.a[2])); m.SetColor("_Tint2", new Color(k.b[0], k.b[1], k.b[2])); m.SetFloat("_Scale", k.scale); m.SetFloat("_Relief", k.photo == null ? 0f : n is "Slab" or "SlabWarm" ? 0.5f : n is "Limestone" or "Ashlar" ? 1f : 1.4f); m.SetFloat("_Moss", k.moss); m.SetFloat("_Smooth", k.smooth); m.SetFloat("_Metal", k.metal); if (k.glow > 0) m.SetColor("_Glow", new Color(k.glow, k.glow, k.glow, 0.45f)); if (n == "Shroud") m.SetFloat("_Wind", 0.1f); if (k.leaf) { m.SetFloat("_Through", 0.4f); m.SetFloat("_Wind", n[0] == 'J' ? 0.09f : 0.02f); } return true;
        }

        /// <summary>A tube of light: self-lit, its strength comes from the portal (or stays as it is for a sign).</summary>
        static Material NeonMat(string key, Color a, Color b, float strength) { string n = "Neon " + key; if (_old.TryGetValue(n, out var h) && h != null) return h; var m = new Material(Shader.Find("NewGame/Carved")) { name = n, enableInstancing = true }; m.SetColor("_Tint", a); m.SetColor("_Tint2", b); m.SetFloat("_Moss", 0); m.SetFloat("_Window", 0); m.SetColor("_Glow", new Color(strength, strength, strength, 0.5f)); return _old[n] = Overwrite(m, $"{VArt}/{n}.mat"); }

        struct Way { public string Key, Model, Title, Line, Scene; public int Depth, Style; public float X, Z, Yaw; public bool Open; public Color A, B, Tint, Deep, Bright; }
        static readonly Way[] Ways =
        {
            new Way { Key = "forest", Model = "portal_forest", Title = "The Gate of Embers", Line = "Warm wind. Something large breathes", Scene = "Fortress", X = 10.96f, Z = 10.96f, Yaw = 225, Open = true, A = new Color(1, .15f, .01f), B = new Color(1, .32f, .035f), Tint = new Color(1f, .55f, .15f), Deep = new Color(.022f, .075f, .07f), Bright = new Color(1.7f, .8f, .18f) },
            new Way { Key = "sun", Model = "portal_sun", Title = "The Gate of Noon", Line = "Brass and burning sand", Scene = "Dungeon", Depth = 5, Style = 2, X = 10.96f, Z = -10.96f, Yaw = 315, A = new Color(1, .62f, .06f), B = new Color(1, .85f, .3f), Tint = new Color(1f, .82f, .35f), Deep = new Color(.5f, .2f, .05f), Bright = new Color(1.5f, .95f, .35f) },
            new Way { Key = "tide", Model = "portal_tide", Title = "The Gate of Tides", Line = "Warm rain, and something of iron under the water", Scene = "Jungle", Style = 1, X = -10.96f, Z = 10.96f, Yaw = 135, Open = true, A = new Color(.05f, .9f, .35f), B = new Color(.4f, 1f, .5f), Tint = new Color(.35f, 1f, .55f), Deep = new Color(.01f, .15f, .08f), Bright = new Color(.4f, 1.3f, .6f) },
            new Way { Key = "moon", Model = "portal_moon", Title = "The Gate of the Moon", Line = "A night without a morning", Scene = "Dungeon", Depth = 4, Style = 3, X = -12f, Z = -12f, Yaw = 45, A = new Color(.3f, .09f, 1), B = new Color(.48f, .26f, 1), Tint = new Color(.62f, .5f, 1f), Deep = new Color(.05f, .03f, .17f), Bright = new Color(.65f, .4f, 1.5f) },
        };

        /// <summary>A portal piece with everything that makes it work. Used by the village (four) and by the fortress (the way back).</summary>
        static CandlePortal PortalAt(Way w, Vector3 at, float yaw, bool stones)
        {
            var root = Old(w.Model, at, yaw, 1f, 0); if (root == null) return null; root.name = "Portal " + w.Key; var neon = NeonMat(w.Key, w.A, w.B, 3f); var tubes = new List<Renderer>(); foreach (var r in root.GetComponentsInChildren<MeshRenderer>()) { string n = r.name.Split('.')[0]; if (n == "Surface") Object.DestroyImmediate(r.gameObject); else if (n == "Neon" || n == "Embers") { r.sharedMaterials = r.sharedMaterials.Select(_ => neon).ToArray(); r.shadowCastingMode = ShadowCastingMode.Off; tubes.Add(r); } }
            var p = root.AddComponent<CandlePortal>(); p.Key = w.Key; p.Title = w.Title; p.Line = w.Line; p.Scene = w.Scene; p.Depth = w.Depth; p.OpenFromStart = w.Open; p.Tint = w.Tint; p.Glow = new Color(2.6f, 2.6f, 2.6f);
            var m = new Material(Shader.Find("NewGame/Veil")) { name = "Veil " + w.Key }; m.SetFloat("_Style", w.Style); m.SetFloat("_Aspect", 4.6f / 2.6f); m.SetColor("_A", w.Deep); m.SetColor("_B", w.Bright); m = Overwrite(m, $"{VArt}/Veil {w.Key}.mat"); var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(q.GetComponent<Collider>()); q.name = "Veil"; q.transform.SetParent(root.transform, false); q.transform.localPosition = new Vector3(0, 2.3f, 0); q.transform.localScale = new Vector3(2.7f, 4.65f, 1); p.Veil = q.GetComponent<Renderer>(); p.Veil.sharedMaterial = m; p.Veil.shadowCastingMode = ShadowCastingMode.Off;
            var l = new GameObject("Portal light").AddComponent<Light>(); l.transform.SetParent(root.transform, false); l.transform.localPosition = new Vector3(0, 2.2f, 1.9f); l.type = LightType.Point; l.color = w.Tint; l.intensity = 9f; l.range = 9f; p.Lamp = l;
            foreach (var s in new[] { -1, 1 }) { var c = new GameObject("Portal side"); c.transform.SetParent(root.transform, false); var b = c.AddComponent<BoxCollider>(); b.center = new Vector3(s * 2.45f, 2f, 0); b.size = new Vector3(2.1f, 4f, 1.7f); }
            var near = new List<Altar>(); if (stones) foreach (var s in new[] { -1, 1 })
            {
                var o = root.transform.TransformPoint(new Vector3(s * 2.75f, 0, 2.5f)); var a = Old("altar_stone", o, yaw - s * 12f, 1f, 0); if (a == null) continue; a.name = $"Altar {w.Key} {s}"; var al = a.AddComponent<Altar>(); al.Portal = p; al.Side = s < 0 ? 0 : 1; var rings = new List<Renderer>(); foreach (var r in a.GetComponentsInChildren<MeshRenderer>()) if (r.name.StartsWith("Neon")) { r.sharedMaterials = r.sharedMaterials.Select(_ => neon).ToArray(); r.shadowCastingMode = ShadowCastingMode.Off; rings.Add(r); } al.Neon = rings.ToArray();
                var coin = Old("candle_coin", o + Vector3.up * 1.12f, yaw, 1.25f, 0); if (coin != null) { coin.transform.SetParent(a.transform, true); al.Coin = coin.transform; } var gl = new GameObject("Coin light").AddComponent<Light>(); gl.transform.SetParent(a.transform, false); gl.transform.localPosition = Vector3.up * 1.7f; gl.type = LightType.Point; gl.color = w.Tint; gl.range = 4f; gl.intensity = 4f; al.Glow = gl; var bc = a.AddComponent<CapsuleCollider>(); bc.radius = 0.62f; bc.height = 2.4f; bc.center = Vector3.up * 0.6f; near.Add(al);
            }
            p.Stones = near.ToArray(); p.Neon = tubes.ToArray(); return p;
        }

        /// <summary>Glass tubes along lines, for light laid into the paving and for signs.</summary>
        static Renderer Tube(string name, Transform parent, Material mat, float rad, params Vector3[][] lines)
        {
            var v = new List<Vector3>(); var no = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>(); const int K = 6;
            foreach (var l in lines) { int b = v.Count; for (int i = 0; i < l.Length; i++) { var d = (l[Mathf.Min(i + 1, l.Length - 1)] - l[Mathf.Max(i - 1, 0)]).normalized; var u = Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up).normalized; var w = Vector3.Cross(d, u); for (int k = 0; k < K; k++) { float a = k * Mathf.PI * 2 / K; var n = u * Mathf.Cos(a) + w * Mathf.Sin(a); v.Add(l[i] + n * rad); no.Add(n); c.Add(new Color(1, 0.55f + 0.2f * Mathf.Sin(i * 0.7f), 0, 1)); if (i > 0) { int p = b + (i - 1) * K + k, q = b + (i - 1) * K + (k + 1) % K; t.AddRange(new[] { p, p + K, q, q, p + K, q + K }); } } } }
            var m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 }; m.SetVertices(v); m.SetNormals(no); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateBounds(); m = Overwrite(m, $"{VArt}/{name}.asset"); var g = new GameObject(name); g.transform.SetParent(parent, false); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; return r;
        }
        static Vector3[] Arc(float r, float a0, float a1, float y, int n = 24) => Enumerable.Range(0, n + 1).Select(i => { float a = Mathf.Lerp(a0, a1, i / (float)n) * Mathf.Deg2Rad; return new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r); }).ToArray();
        static Vector3[] Curve(Vector3 a, Vector3 b, Vector3 c, int n = 14) => Enumerable.Range(0, n + 1).Select(i => { float k = i / (float)n; return Vector3.Lerp(Vector3.Lerp(a, b, k), Vector3.Lerp(b, c, k), k); }).ToArray();

        /// <summary>The 9th Messenger beside the great candle: a small, happy reaper (the model is drawn 9 m high and stands here at a quarter of that).</summary>
        static void Ninth()
        {
            var at = new Vector3(-4.3f, 0, 4.3f); var root = new GameObject("The 9th Messenger"); root.transform.SetParent(_lv.transform); root.transform.SetPositionAndRotation(at, Quaternion.Euler(0, 215, 0)); var g = Old("reaper", at, 215, 0.25f, 0); if (g == null) return; g.transform.SetParent(root.transform, true); var c = root.AddComponent<CapsuleCollider>(); c.radius = 0.5f; c.height = 2.3f; c.center = Vector3.up * 1.15f; Take(at.x, at.z, 1.1f);
            var v = new GameObject("Voice of the 9th Messenger"); v.transform.SetParent(_lv.transform); v.transform.SetPositionAndRotation(at + root.transform.forward * 0.4f, root.transform.rotation); var n = v.AddComponent<Npc>(); n.Id = "messenger"; n.DisplayName = "The 9th Messenger"; n.Look = "none"; n.Reach = 2.6f; n.Role = "folk"; n.Idle = "Eight came before me. I am the ninth. The message is short, and it is not ready."; n.Big = root.transform; n.FaceAt = new Vector3(0, 1.62f, 0.05f); n.FaceFrom = new Vector3(0.42f, 1.72f, 2.5f); var m = root.AddComponent<Messenger>(); m.Voice = n;
            var l = new GameObject("Eye light").AddComponent<Light>(); l.transform.SetParent(root.transform, false); l.transform.localPosition = new Vector3(0, 1.75f, 1.1f); l.type = LightType.Point; l.color = new Color(1f, 0.86f, 0.66f); l.range = 2.4f; l.intensity = 1.2f; m.EyeLight = l; var rim = new GameObject("Rim light").AddComponent<Light>(); rim.transform.SetParent(root.transform, false); rim.transform.localPosition = new Vector3(-1.3f, 3f, 2f); rim.type = LightType.Spot; rim.spotAngle = 80f; rim.range = 5f; rim.intensity = 5f; rim.color = new Color(1f, 0.9f, 0.78f); rim.transform.LookAt(root.transform.TransformPoint(new Vector3(0, 1.2f, 0)));
        }

        /// <summary>Four portals: up, right, left and down on the screen, the candle in the middle. Neon runs from the square to each.</summary>
        static void Portals()
        {
            foreach (var w in Ways)
            {
                var at = new Vector3(w.X, 0, w.Z); var p = PortalAt(w, at, w.Yaw, true); if (p == null) continue; var mat = NeonMat(w.Key, w.A, w.B, 3f); const float Y = 0.035f; float dir = Mathf.Atan2(w.X, w.Z) * Mathf.Rad2Deg; var to = at.normalized; var fwd = Quaternion.Euler(0, w.Yaw, 0) * Vector3.forward; bool back = Vector3.Dot(fwd, to) > 0.2f; var door = at + (back ? -fwd * 1.2f : fwd * 1.2f); var side = new Vector3(to.z, 0, -to.x); var lines = new List<Vector3[]> { Arc(8.95f, dir - 38f, dir + 38f, Y, 40), Arc(9.12f, dir - 30f, dir + 30f, Y, 40) };
                foreach (var s in new[] { -1, 1 }) { var a = to * 9.1f + side * s * 1.5f + Vector3.up * Y; var e = door + Quaternion.Euler(0, w.Yaw, 0) * Vector3.right * (s * (Vector3.Dot(Quaternion.Euler(0, w.Yaw, 0) * Vector3.right, side) > 0 ? 1f : -1f)) * 1.15f + Vector3.up * Y; lines.Add(Curve(a, (a + e) / 2 + side * s * 0.5f, e)); lines.Add(Arc(9.6f, dir + s * 12f, dir + s * 21f, Y, 8)); }
                foreach (var s in p.Stones) { var o = s.transform.position + Vector3.up * Y; lines.Add(Arc(0.95f, 0, 360, Y, 28).Select(q => q + s.transform.position).ToArray()); var e = at + fwd * 0.9f + (o - at).WithY(0).normalized * 1.3f + Vector3.up * Y; lines.Add(Curve(o + (e - o).normalized * 0.95f, (o + e) / 2 + fwd * 0.5f, e)); }
                var line = Tube("Neon way " + w.Key, _lv.transform, mat, 0.045f, lines.ToArray()); p.Neon = p.Neon.Append(line).ToArray(); EditorUtility.SetDirty(p);
            }
        }

        /// <summary>Neon signs over the market stalls: a sword, a flask, a scroll and a coin.</summary>
        static void Sign(string what, Vector3 at, float yaw, Color c)
        {
            Vector3 P(float x, float y) => new Vector3(x, y, 0); Vector3[] Ring(float x, float y, float r, float sx = 1) => Enumerable.Range(0, 25).Select(i => P(x + sx * r * Mathf.Cos(i * Mathf.PI / 12), y + r * Mathf.Sin(i * Mathf.PI / 12))).ToArray(); var l = new List<Vector3[]>();
            switch (what)
            {
                case "sword": l.Add(new[] { P(-.07f, -.2f), P(-.07f, .42f), P(0, .6f), P(.07f, .42f), P(.07f, -.2f) }); l.Add(new[] { P(-.26f, -.2f), P(.26f, -.2f) }); l.Add(new[] { P(0, -.2f), P(0, -.46f) }); l.Add(Ring(0, -.52f, .06f)); break;
                case "flask": l.Add(Enumerable.Range(0, 21).Select(i => { float a = (110 + i * 16) * Mathf.Deg2Rad; return P(.33f * Mathf.Cos(a), -.15f + .33f * Mathf.Sin(a)); }).ToArray()); l.Add(new[] { P(-.11f, .16f), P(-.11f, .45f) }); l.Add(new[] { P(.11f, .16f), P(.11f, .45f) }); l.Add(new[] { P(-.18f, .46f), P(.18f, .46f) }); l.Add(new[] { P(-.31f, -.1f), P(-.1f, -.03f), P(.1f, -.15f), P(.31f, -.08f) }); break;
                case "scroll": l.Add(new[] { P(-.25f, .4f), P(.25f, .4f), P(.25f, -.35f), P(-.25f, -.35f), P(-.25f, .4f) }); l.Add(Ring(-.3f, .4f, .07f)); l.Add(Ring(.3f, -.35f, .07f)); for (int i = 0; i < 3; i++) l.Add(new[] { P(-.15f, .22f - i * .17f), P(.15f, .22f - i * .17f) }); break;
                default: l.Add(Ring(0, 0, .42f)); l.Add(Ring(0, 0, .34f)); l.Add(new[] { P(-.05f, -.2f), P(-.05f, .04f), P(.05f, .04f), P(.05f, -.2f), P(-.05f, -.2f) }); l.Add(new[] { P(0, .06f), P(.06f, .13f), P(0, .25f), P(-.06f, .13f), P(0, .06f) }); break;
            }
            var r = Tube("Neon sign " + what, _lv.transform, NeonMat(what, c * 0.8f, c, 3.2f), 0.022f, l.ToArray()); r.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); r.transform.localScale = Vector3.one * 1.25f; Point(_lv, "Sign light", at + Quaternion.Euler(0, yaw, 0) * Vector3.forward * 0.4f, c, 2.5f, 3.5f, false, 0f);
        }
    }
}
