"""Runs the menu's Lua against a stubbed CET. Needs `pip install lupa`."""
import os
import tempfile
import unittest
from pathlib import Path

try:
    from lupa.luajit21 import LuaRuntime
except ImportError:
    LuaRuntime = None

MOD = Path(__file__).parents[1] / "mod/bin/x64/plugins/cyber_engine_tweaks/mods/spicy_male_npc_remix"

STUBS = """
shares, press, hotkeys, excludedLooks = nil, nil, {}, {}
range, slide, labels = 0, nil, {}
sentGenitals, genitalModeSent = {}, nil
sentPubic, penisFiles, dangles, bigs = {}, {}, {}, {}
watched, nearby, paused = {}, {}, false
-- Someone who changes his look at once when told to.
function newMan(number, look)
  local who = { look = look, own = look, asked = {} }
  local id = { hash = number, man = who }
  who.GetEntityID = function() return id end
  who.IsA = function() return true end
  who.GetCurrentAppearanceName = function() return { value = who.look } end
  who.GetWorldPosition = function() return { x = number, y = 0, z = 0 } end
  who.PrefetchAppearanceChange = function() end
  who.ScheduleAppearanceChange = function(_, name)
    who.asked[#who.asked + 1] = name.value
    if who.isStubborn or (who.ignores or 0) > 0 and name.value ~= 'Cycle' then who.ignores = (who.ignores or 1) - 1 return end
    who.look = name.value == 'Cycle' and 'between' or name.value
    who.rebuilds = who.rebuilds + 1
    if who.look == who.own then who.applied = true end
  end
  return who
end
entry, kind, original, reason, dilation = 'Atlas + RIPPED', 'body', '', '', nil
ImGuiWindowFlags = setmetatable({}, { __index = function() return 1 end })
CName = { new = function(value) assert(value ~= '', 'the game knows no empty name') return { value = value } end }
now, free, squares, manId = 0, nil, 0, 1
os.clock = function() return now end
GetDisplayResolution = function() return 1920, 1080 end
man = { GetEntityID = function() return { hash = manId } end, IsA = function() return true end, GetCurrentAppearanceName = function() return CName.new('look_1') end }
function registerHotkey(id, _, fn) hotkeys[id] = fn end
events, click, texts, available = {}, nil, {}, true
function registerForEvent(name, fn) events[name] = fn end
sentBodies, chosen, tick = {}, {}, nil
bridge = { ClearBodies = function() sentBodies = {} end,
           AddBody = function(_, name) sentBodies[#sentBodies + 1] = 'body ' .. name end,
           AddMesh = function(_, path) sentBodies[#sentBodies + 1] = 'mesh ' .. path end,
           AddMeshPart = function(_, main, cover) sentBodies[#sentBodies + 1] = 'part ' .. main + 0 .. ' ' .. cover + 0 end,
           AddReskin = function(_, from, to, big) sentBodies[#sentBodies + 1] = 'reskin ' .. from .. ' ' .. to .. ' ' .. tostring(big) end,
           Choose = function(_, index, big, on) chosen[(big and 'big ' or 'average ') .. index] = on end,
           Count = function(_, index, big) return big and 0 or index + 5 end,
           SetShares = function(_, a, b, c) shares, garmentsDone = a .. ',' .. b .. ',' .. c, true end,
           ClearGarments = function() garments, fits, garmentsDone = {}, {}, false end,
           AddGarmentFit = function(_, path, body, fitted) fits[#fits + 1] = path .. ' ' .. body .. ' ' .. fitted end, SetBarefoot = function(_, on) bare = on end,
           AddGarment = function(_, category, path, colour, mask, hides, isBig, open)
             garments[#garments + 1] = { category = category, path = path, colour = colour, mask = mask, hides = hides, isBig = isBig, open = open } end,
           ClearGenitals = function() sentGenitals = {} end,
           ClearOutfits = function() keptOutfits = {} end,
           KeepOutfit = function(_, look, ...) keptOutfits[#keptOutfits + 1] = look.value .. ' ' .. table.concat({ (select(1, ...)), (select(2, ...)), (select(3, ...)), (select(4, ...)), (select(5, ...)), tostring((select(6, ...))) }, ',') end,
           KeepGarment = function(_, path, colour, mask, hides, isBig, open) keptOutfits[#keptOutfits + 1] = path .. ' ' .. colour .. ' ' .. mask .. ' ' .. hides .. ' ' .. tostring(isBig) .. ' ' .. tostring(open) end,
           OutfitOf = function() return outfit or {} end,
           ClearPubicHair = function() sentPubic = {} end,
           AddPubicFit = function(_, body, start) sentPubic[#sentPubic + 1] = 'fit ' .. body .. ' ' .. start end,
           AddPubicShape = function(_, shape) sentPubic[#sentPubic + 1] = 'shape ' .. shape end,
           SetHairy = function(_, index, on) if on then sentPubic[#sentPubic + 1] = 'hairy ' .. index end end,
           SetPubicMode = function(_, mode) sentPubic[#sentPubic + 1] = 'mode ' .. mode end,
           AddGenital = function(_, path, vertices, part, tone, file, dangle, big0, big1, bigDangle0, bigDangle1) dangles[file] = dangle; bigs[file] = big0 .. '|' .. big1 .. '|' .. bigDangle0 .. '|' .. bigDangle1; penisFiles[#penisFiles + 1] = file; sentGenitals[#sentGenitals + 1] = path .. ' ' .. vertices .. (part > 0 and ' part ' .. part or '') .. tone end,
           AddGenitalSkin = function(_, index, skin) sentGenitals[#sentGenitals + 1] = 'skin ' .. index .. ' ' .. skin end,
           MarkGenital = function(_, index, kind) sentGenitals[#sentGenitals + 1] = 'mark ' .. index .. ' ' .. kind end,
           SetGenitalMode = function(_, mode) genitalModeSent = mode end,
           SetJiggle = function(_, on) jiggleSent = on end,
           Describe = function() return "some man" end,
           Info = function() return { 'look_1', 'Character.Man', entry, kind, '03_ca_senna', original, reason, genitalIndex or '-1', pubicLook or '', trousers or '', trouserColour or '' } end,
           RangeInUse = function() return 30 end, Range = function() return range end, SetRange = function(_, new) range = new end,
           SetExcluded = function(_, look, on) excludedLooks[look.value] = on end,
           WatchRebuild = function(_, who, ticket) if who.reason then return who.reason end
             for _, other in pairs(watched) do if other == who or other.own == who.own then return 'busy' end end
             watched[ticket], who.rebuilds, who.applied = who, 0, false return '' end,
           Reroll = function(_, ticket) local who = watched[ticket] who.rolls = (who.rolls or 0) + 1 end,
           StopWatching = function(_, ticket) assert(watched[ticket]) watched[ticket] = nil end,
           Rebuilds = function(_, ticket) return isSilent and 0 or watched[ticket].rebuilds end,
           IsApplied = function(_, ticket) return watched[ticket].applied end, RebuildNote = function() return 'note' end,
           MenNearby = function() return nearby end, SearchNote = function() return 'note' end,
           ChangedSinceLoad = function() return 7 end, Report = function() return {'changed: 7', 'x'} end }
Game = { GetPlayer = function() return { GetWorldPosition = function() return { x = 0, y = 0, z = 0 } end } end, GetTargetingSystem = function() return {
  GetLookAtObject = function() return man end } end, GetScriptableSystemsContainer = function() return { Get = function(_, name)
  assert(name == 'SpicyMaleNpcRemix.BodyTweaksBridge'); return available and bridge or nil end } end }
timeSystem = { SetIgnoreTimeDilationOnLocalPlayerZero = function(_, on) free = on end, SetTimeDilation = function(_, reason, speed) dilation = reason.value .. ' ' .. speed end, UnsetTimeDilation = function() if not stuck then dilation = nil end end,
  IsTimeDilationActive = function() return dilation ~= nil end }
Game.FindEntityByID = function(id) return id.man and not id.man.isGone and id.man or nil end
Game.GetSystemRequestsHandler = function() return { IsGamePaused = function() return paused end, IsPreGame = function() return isMainMenu == true end } end
Game.GetTimeSystem = function() return timeSystem end
-- As strict as the game: unknown names, wrong types and a Begin without its End are errors.
local function names(list)
  local known = {}
  for name in list:gmatch('%S+') do known[name] = 1 end
  return setmetatable({}, { __index = function(_, name) return known[name] or error('unknown name ' .. tostring(name)) end })
end
ImGuiCond = names('Always Once FirstUseEver Appearing')
ImGuiCol = names('Text CheckMark SliderGrab Header HeaderHovered HeaderActive Button ButtonHovered ButtonActive')
ImGuiTableFlags, ImGuiTableColumnFlags = names('RowBg'), names('WidthStretch WidthFixed')
open, colors, indents, tab, headers, closed = {}, 0, 0, nil, {}, {}
local function text(value) assert(type(value) == 'string', 'not a text: ' .. type(value)) return value end
local function number(...) for index = 1, select('#', ...) do assert(type((select(index, ...))) == 'number', 'not a number') end end
local function say(value) texts[#texts + 1] = text(value) end
local function begin(kind) return function(name) text(name) open[#open + 1] = kind return true end end
local function finish(kind) return function() assert(table.remove(open) == kind, 'wrong end of ' .. kind) end end
local function nothing() end
local function clicked(what, label) return what ~= nil and text(label):find(what, 1, true) ~= nil end
ImGui = { GetWindowDrawList = nothing, ImDrawListAddRect = function() squares = squares + 1 end, SameLine = function(x) if x then number(x) end end,
  SetNextWindowPos = number, SetNextWindowSize = number, SetNextWindowSizeConstraints = number, SetWindowFontScale = number, SetNextItemWidth = number, SetCursorPosX = number, GetCursorPosX = function() return 8 end,
  Spacing = nothing, Separator = nothing, AlignTextToFramePadding = nothing, TableNextRow = nothing, TableHeadersRow = nothing, TableNextColumn = nothing,
  Begin = begin('window'), End = finish('window'), BeginChild = begin('child'), EndChild = finish('child'), BeginTabBar = begin('bar'), EndTabBar = finish('bar'),
  -- Without a chosen tab every one is drawn, so that a test need not know where something is.
  BeginTabItem = function(label) if tab and tab ~= label then return false end open[#open + 1] = 'tab' return true end, EndTabItem = finish('tab'),
  BeginTable = begin('table'), EndTable = finish('table'), TableSetupColumn = text,
  CollapsingHeader = function(label) headers[#headers + 1] = text(label) return not closed[label:match('###(.*)$')] end, SetNextItemOpen = function(on) assert(type(on) == 'boolean') end,
  Indent = function() indents = indents + 1 end, Unindent = function() indents = indents - 1 end,
  PushStyleColor = function(...) number(...) colors = colors + 1 end, PopStyleColor = function(count) number(count) colors = colors - count end,
  Text = say, TextWrapped = say, TextDisabled = say, BulletText = say, TextColored = function(r, g, b, a, value) number(r, g, b, a) say(value) end,
  IsItemHovered = function() return true end, SetTooltip = function(value) tips[#tips + 1] = text(value) end,
  GetFontSize = function() return 18 end, GetFrameHeightWithSpacing = function() return 28 end, GetContentRegionAvail = function() return 700, 600 end, CalcTextSize = function() return 40, 18 end,
  ProgressBar = function(part, x, y, label) number(part, x, y) assert(part >= 0 and part <= 1) say(label) end,
  Checkbox = function(label, on) assert(type(on) == 'boolean') labels[text(label)] = on; if label == tick then return not on, true end return on, false end,
  -- Moves the slider for the distance unless slideOn names another one.
  SliderInt = function(label, value) if slide and text(label) == (slideOn or '##distance') then return slide, true end return value, false end,
  IsItemActive = function() return isHeld == true end, Button = function(label, x, y) if x then number(x, y) end return clicked(press, label) end, SmallButton = function(label) return clicked(press, label) end,
  InputText = function(label, value, size) text(label) number(size) return typed or text(value), typed ~= nil end,
  RadioButton = function(label, on) assert(type(on) == 'boolean') radio[text(label)] = on return clicked(click, label) end }
tips, radio = {}, {}
-- Everything that was begun must be ended after each frame.
local register = registerForEvent
function registerForEvent(name, fn)
  register(name, name ~= 'onDraw' and fn or function()
    fn()
    assert(#open == 0 and colors == 0 and indents == 0, 'something was not ended')
  end)
end
"""


BODIES = """B\tAdonis
P\ta.mesh
C\t0\t3
C\t7\t192
P\tarm.mesh
C\t8\t256
S\tRIPPED
R\tx.mesh\ty.mesh\t0
R\tbig.mesh\tz.mesh\t1
G\tthe game's own\tmnb\\genitals\\g1.mesh\t1098\t18x16x18
G\tBag of Dicks\tmnb\\genitals\\g2.mesh\t6939\t20x15x25
"""


@unittest.skipUnless(LuaRuntime, "lupa is not installed")
class MenuTest(unittest.TestCase):
    def test_saved_outfits(self):
        previous = os.getcwd()
        with tempfile.TemporaryDirectory() as folder:
            os.chdir(folder)
            try:
                lua = LuaRuntime()
                script = (MOD / "init.lua").read_text(encoding="utf-8")
                lua.execute(STUBS)
                lua.execute(script)
                lua.execute("events.onInit() events.onUpdate(0)")
                kept = lambda: list(lua.eval("keptOutfits").values())
                self.assertEqual(kept(), [])
                # Nobody the mod changed.
                lua.execute("hotkeys.keep_outfit()")
                self.assertFalse(Path("outfits.txt").exists())
                lua.execute(r"outfit = { '2', 'Atlas + RIPPED', '', '0', '', '1', 'legs\\a.mesh', 'leo', '31', '8', '0', '0' } hotkeys.keep_outfit()")
                expected = ["look_1 2,Atlas + RIPPED,,0,,true", "legs\\a.mesh leo 31 8 false false"]
                self.assertEqual(kept(), expected)
                # A new start of the game sends it again, also the empty fields.
                lua.execute("keptOutfits = nil")
                lua.execute(script)
                lua.execute("events.onInit() events.onUpdate(0) events.onOverlayOpen() texts = {} events.onDraw()")
                self.assertEqual(kept(), expected)
                self.assertIn("look_1", list(lua.eval("texts").values()))
                # The button of the menu only saves, it does not release by accident.
                lua.execute("press = 'Save the outfit' events.onDraw() press = nil")
                self.assertEqual(kept(), expected)
                lua.execute("press = 'Release##look_1' events.onDraw() press = nil")
                self.assertEqual((kept(), Path("outfits.txt").read_text()), ([], ""))
                # Without pants, and released with the same key.
                lua.execute("outfit = { '3', '', 'g1.mesh', '2', 'bush', '0' } hotkeys.keep_outfit()")
                self.assertEqual(kept(), ["look_1 3,,g1.mesh,2,bush,false"])
                lua.execute("hotkeys.keep_outfit()")
                self.assertEqual(kept(), [])
                lua.execute("hotkeys.exclude_look() hotkeys.keep_outfit()")
                self.assertEqual(kept(), [])
            finally:
                os.chdir(previous)

    def test_modes_and_report(self):
        previous = os.getcwd()
        with tempfile.TemporaryDirectory() as folder:
            os.chdir(folder)
            try:
                lua = LuaRuntime()
                script = (MOD / "init.lua").read_text(encoding="utf-8")
                lua.execute(STUBS)
                lua.execute(script)
                lua.execute("events.onInit() events.onUpdate(0) events.onOverlayOpen() events.onDraw()")
                self.assertEqual(len(lua.eval("labels")), 0)

                Path("bodies.txt").write_text(BODIES, encoding="utf-8")
                # Known and not ticked, so that nothing is chosen.
                Path("settings.txt").write_text("logging=1\nknownbody=Adonis\nknownbody=RIPPED\n")
                lua.execute(script)
                lua.execute("events.onInit() events.onUpdate(0) events.onOverlayOpen() events.onDraw()")
                self.assertEqual(list(lua.eval("sentBodies").values()), [
                    "body Adonis", "mesh a.mesh", "part 0 3", "part 7 192", "mesh arm.mesh", "part 8 256",
                    "body RIPPED", "reskin x.mesh y.mesh false", "reskin big.mesh z.mesh true"])
                # Every G line is passed on as a possible source, with the default mode "Flaccid". A fresh
                # install has nothing ticked, so the meshes the game ships are on by default — flaccid,
                # because the game never shows them erect, and they have no erect box at all.
                self.assertEqual(list(lua.eval("sentGenitals").values()),
                                 ["mnb\\genitals\\g1.mesh 1098", "mark 0 flaccid", "mnb\\genitals\\g2.mesh 6939"])
                self.assertEqual(lua.eval("genitalModeSent"), 3)
                # Without a selection the game's own is active.
                self.assertTrue(lua.eval("chosen['average -1'] and chosen['big -1']"))
                # New bodies are not offered for big men.
                self.assertEqual(sorted(x for x in lua.eval("labels") if "##average" in x or "##big" in x), [
                    "Own skin##average0", "RIPPED##average1", "RIPPED##big1", "The game's own##average-1", "The game's own##big-1"])
                for label in ("Own skin##average0", "RIPPED##big1"):
                    lua.execute(f"tick = '{label}' events.onDraw() tick = nil")
                self.assertTrue(lua.eval("chosen['average 0'] and chosen['big 1'] and not chosen['average -1'] and not chosen['big -1']"))
                # Without the last entry the game's own comes back, and cannot be switched off alone.
                lua.execute("tick = 'Own skin##average0' events.onDraw() tick = nil")
                self.assertTrue(lua.eval("chosen['average -1'] and not chosen['average 0']"))
                lua.execute('tick = "The game\'s own##average-1" events.onDraw() tick = nil')
                self.assertTrue(lua.eval("chosen['average -1']"))
                lua.execute("tick = 'Own skin##average0' events.onDraw() tick = nil headers = {} events.onDraw()")
                # One group alone, as for the big men, gets no header.
                self.assertEqual([x for x in lua.eval("headers").values() if "average" in x or "big" in x],
                                 ["The game's body with another skin###averageThe game's body with another skin", "Adonis  (1 selected)###averageAdonis"])
                # Ticked again next to a body, it is part of the mix.
                for expected in (True, False):
                    lua.execute('tick = "The game\'s own##average-1" events.onDraw() tick = nil')
                    self.assertEqual(lua.eval("chosen['average -1']"), expected)
                Path("history.txt").unlink()
                lua.execute("slide, slideOn = 100, '##share1' events.onDraw() slide, slideOn = nil, nil hotkeys.show_info() hotkeys.show_info()")
                self.assertEqual(lua.eval("shares"), "100,0,0")
                history = Path("history.txt").read_text().splitlines()
                self.assertEqual([line.split("selected: ")[1] for line in history],
                                 ["shares: topless 100, sexy pants 0, naked 0, unaltered 0",
                                  "noted Body: Atlas | Skin: RIPPED | Skin tone: 03_ca_senna | Penis: none added | Look: look_1 | Record: Character.Man | Parts: some man"])
                # Genitals: the models are listed, one can be marked and the mode set.
                lua.execute("texts, tips, radio = {}, {}, {} events.onDraw()")
                self.assertIn('Bag of Dicks', list(lua.eval("texts").values()))
                self.assertIn('Bag of Dicks\n20x15x25 cm, 6939 vertices', list(lua.eval("tips").values()))
                # A model of the game cannot be erect at all; the others can be either, not both.
                self.assertEqual({x: on for x, on in lua.eval("radio").items() if x[-1] in "12"}, {
                    "##off1": False, "##flaccid1": True, "##off2": True, "##flaccid2": False, "##erect2": False})
                pick = lambda label: lua.execute(f"click = '{label}' events.onDraw() click = nil")
                pick("##erect2")
                marks = list(lua.eval("sentGenitals").values())
                self.assertIn('mark 1 erect', marks)
                self.assertNotIn('mark 1 flaccid', marks)
                settings = Path("settings.txt").read_text()
                self.assertIn('genitalsset=1', settings)
                self.assertIn('erect=mnb\\genitals\\g2.mesh', settings)
                self.assertNotIn('flaccid=mnb\\genitals\\g2.mesh', settings)
                # Choosing the other shape drops the first one.
                pick("##flaccid2")
                marks = list(lua.eval("sentGenitals").values())
                self.assertIn('mark 1 flaccid', marks)
                self.assertNotIn('mark 1 erect', marks)
                self.assertIn('flaccid=mnb\\genitals\\g2.mesh', Path("settings.txt").read_text())
                self.assertNotIn('erect=mnb\\genitals\\g2.mesh', Path("settings.txt").read_text())
                pick("##off1")
                self.assertFalse([x for x in lua.eval("sentGenitals").values() if x.startswith("mark 0")])
                pick("Erect##penis")
                self.assertEqual(lua.eval("genitalModeSent"), 2)
                self.assertIn('genitalmode=2', Path("settings.txt").read_text())
                lua.execute("texts = {} events.onDraw()")
                self.assertIn('No model is set to erect, so the flaccid ones are used.', list(lua.eval("texts").values()))
                pick("##off2")
                lua.execute("texts = {} events.onDraw()")
                self.assertIn('No model is chosen, so the most detailed one is used.', list(lua.eval("texts").values()))
                pick("##flaccid1")
                # The information window pauses the game, also without the overlay.
                lua.execute(r"""events.onOverlayClose() entry, kind, original = 'RIPPED', 'skin', 'base\\big.mesh'
                    texts = {} hotkeys.show_info() events.onDraw()""")
                self.assertTrue(lua.eval("dilation").startswith("MaleNpcBodyInfo 0.0001"))
                # Label and text are two items on one line.
                def info():
                    items = list(lua.eval("texts").values())
                    return [": ".join(pair) for pair in zip(items[::2], items[1::2])]
                self.assertEqual(info()[:7], [
                    "Body: the game's own", "Skin: RIPPED", "Skin tone: 03_ca_senna", "Penis: none added", "Look: look_1", "Record: Character.Man",
                    "Original mesh: big.mesh"])
                # It follows the view. Only men who stay in the crosshair for a second are noted.
                self.assertTrue(lua.eval("free") and lua.eval("squares") > 0)
                notes = lambda: Path("history.txt").read_text().count("noted")
                before = notes()
                lua.execute("manId, entry, now = 2, 'Atlas', now + 0.2 genitalIndex = '0' events.onUpdate(0) texts = {} events.onDraw() genitalIndex = nil")
                self.assertIn("Penis: the game's own, 18x16x18 cm, flaccid", info())
                self.assertIn("Skin: Atlas", info())
                lua.execute("manId, entry, now = 3, 'RIPPED', now + 0.2 events.onUpdate(0)")
                self.assertEqual(notes(), before)
                for _ in range(2):
                    lua.execute("now = now + 1.1 events.onUpdate(0)")
                    self.assertEqual(notes(), before + 1)
                lua.execute("seen, man = man, nil now = now + 0.2 events.onUpdate(0) texts = {} events.onDraw() man = seen")
                self.assertIn("Nobody in the crosshair: aim at a man", info())
                lua.execute("hotkeys.show_info() texts = {} events.onDraw()")
                self.assertFalse(lua.eval("free"))
                self.assertIsNone(lua.eval("dilation"))
                self.assertEqual(len(lua.eval("texts")), 0)
                lua.execute("reason, entry, kind = 'special skin', '', '' hotkeys.show_info() texts = {} events.onDraw() hotkeys.show_info()")
                self.assertIn("Left alone: special skin", info())
                # If the game ignores that, normal speed is set instead.
                lua.execute("stuck = true hotkeys.show_info() hotkeys.show_info() for _ = 1, 10 do events.onUpdate(0) end")
                self.assertEqual(lua.eval("dilation"), "MaleNpcBodyInfo 1")
                Path("history.txt").write_text(Path("history.txt").read_text().split("the pause was")[0].rsplit("\n", 1)[0] + "\n")
                lua.execute("stuck, dilation = nil, nil events.onOverlayOpen()")
                Path("CHANGELOG.md").write_text("# Mod\n\n## 1.2.3 (today)\n## 1.2.2\n")
                lua.execute("events.onInit() texts = {} events.onDraw()")
                # Counts per entry: the game's own is -1. Unticked entries without men show none.
                shown = [text for text in lua.eval("texts").values() if text.endswith(" men") and text[:-4].isdigit()]
                self.assertEqual(shown[:2], ["4 men", "6 men"])
                self.assertIn("1.2.3", list(lua.eval("texts").values()))
                for typed, expected in ((30, 30), (999, 75), (19, 0), (-5, 0)):
                    lua.execute(f"slide = {typed} events.onDraw() slide = nil")
                    self.assertEqual(lua.eval("range"), expected)
                    lua.execute("texts = {} events.onDraw()")
                    asks = any("Restart the game to use the new distance" in text for text in lua.eval("texts").values())
                    self.assertEqual(asks, expected != 30)
                lua.execute("slide = 30 events.onDraw() slide = nil events.onOverlayClose()")
                lua.execute("hotkeys.exclude_look()")
                self.assertTrue(lua.eval("excludedLooks.look_1"))
                self.assertEqual(Path("excluded.txt").read_text(), "look_1\n")
                # The message says who. It shows without the overlay and goes away.
                messages = "texts = {} events.onDraw()"
                lua.execute(messages)
                self.assertEqual(list(lua.eval("texts").values()),
                                 ["Blocked: look_1"])
                lua.execute("events.onUpdate(7) " + messages)
                self.assertEqual(len(lua.eval("texts")), 0)
                # The list: remove one, then all after a question.
                lua.execute("""for _, look in ipairs({ 'look_2', 'look_3' }) do
                    man.GetCurrentAppearanceName = function() return CName.new(look) end hotkeys.exclude_look() end
                    man.GetCurrentAppearanceName = function() return CName.new('look_1') end events.onOverlayOpen()""")
                button = lambda label: lua.execute(f"press = '{label}' events.onDraw() press = nil texts = {{}} events.onDraw()")
                button("no such button")
                self.assertEqual([x for x in lua.eval("texts").values() if x.startswith("look_")], ["look_1", "look_2", "look_3"])
                button("Remove##look_2")
                self.assertEqual(sorted(Path("excluded.txt").read_text().split()), ["look_1", "look_3"])
                self.assertFalse(lua.eval("excludedLooks.look_2"))
                button("Clear the list")
                self.assertIn("Remove all 2 entries?", list(lua.eval("texts").values()))
                button("No##clear")
                self.assertNotIn("Remove all 2 entries?", list(lua.eval("texts").values()))
                button("Clear the list")
                button("Yes##clear")
                self.assertEqual(Path("excluded.txt").read_text(), "")
                self.assertFalse(lua.eval("excludedLooks.look_1 or excludedLooks.look_3"))
                self.assertTrue([x for x in lua.eval("texts").values() if x.startswith("Nobody is blocked.")])
                lua.execute("events.onOverlayClose() hotkeys.exclude_look() events.onUpdate(7)")
                # The updates above took long enough for a report.
                Path("report.txt").unlink()
                # A new game start reads the list and passes it on.
                lua.execute("excludedLooks, chosen, shares, range = {}, {}, nil, 0")
                lua.execute((MOD / "init.lua").read_text(encoding="utf-8"))
                lua.execute("events.onInit() events.onUpdate(0)")
                self.assertTrue(lua.eval("excludedLooks.look_1"))
                self.assertTrue(lua.eval("chosen['average 0'] and chosen['big 1'] and not chosen['average 1']"))
                self.assertEqual((lua.eval("shares"), lua.eval("range")), ("100,0,0", 30))
                lua.execute("events.onOverlayOpen() slide, slideOn = 40, '##share3' events.onDraw() slide, slideOn = nil, nil")
                self.assertEqual(lua.eval("shares"), "60,0,40")
                lua.execute("hotkeys.exclude_look()")
                self.assertFalse(lua.eval("excludedLooks.look_1"))
                self.assertEqual(Path("excluded.txt").read_text(), "")
                lua.execute("events.onOverlayOpen() available = false events.onUpdate(11) events.onDraw()")
                self.assertFalse(Path("report.txt").exists())
                self.assertIn("No game loaded", lua.eval("texts[#texts]"))
                lua.execute("available = true events.onUpdate(11)")
                self.assertEqual(Path("report.txt").read_text(), "changed: 7\nx\n")
            finally:
                os.chdir(previous)

    def test_the_files_for_troubleshooting_are_off_at_first(self):
        previous = os.getcwd()
        with tempfile.TemporaryDirectory() as folder:
            os.chdir(folder)
            try:
                box = "Write report.txt and history.txt##logging"
                there = lambda: [name for name in ("report.txt", "history.txt") if Path(name).exists()]
                def start():
                    lua = LuaRuntime()
                    lua.execute(STUBS)
                    lua.execute((MOD / "init.lua").read_text(encoding="utf-8"))
                    lua.execute("events.onInit() events.onUpdate(11) events.onOverlayOpen() slide, slideOn = 40, '##share3' events.onDraw() slide, slideOn = nil, nil hotkeys.show_info() hotkeys.show_info()")
                    return lua
                lua = start()
                self.assertEqual((lua.eval("labels")[box], there()), (False, []))
                lua.execute(f"tick = '{box}' events.onDraw() tick = nil")
                self.assertEqual(there(), ["report.txt", "history.txt"])
                # It stays on, and off again nothing more is written.
                Path("report.txt").unlink()
                Path("history.txt").unlink()
                lua = start()
                self.assertEqual((lua.eval("labels")[box], there()), (True, ["report.txt", "history.txt"]))
                lua.execute(f"tick = '{box}' events.onDraw() tick = nil")
                Path("report.txt").unlink()
                Path("history.txt").unlink()
                lua.execute("events.onUpdate(11) slide, slideOn = 40, '##share3' events.onDraw() slide, slideOn = nil, nil")
                self.assertEqual(there(), [])
                start()
                self.assertEqual(there(), [])
            finally:
                os.chdir(previous)

    def test_applying_to_men_who_are_already_there(self):
        previous = os.getcwd()
        with tempfile.TemporaryDirectory() as folder:
            os.chdir(folder)
            try:
                Path("settings.txt").write_text("logging=1\n")
                lua = LuaRuntime()
                lua.execute(STUBS)
                lua.execute("Game.GetPlayer = function() return { GetWorldPosition = function() return { x = 0, y = 0, z = 0 } end } end")
                lua.execute((MOD / "init.lua").read_text(encoding="utf-8"))
                lua.execute("events.onInit() events.onUpdate(0) a, b, c = newMan(1, 'x'), newMan(2, 'x'), newMan(3, 'y') nearby = { c, b, a }")
                asked = lambda who: list(lua.eval(who + ".asked").values())
                wait = lambda seconds: lua.execute(f"for _ = 1, {seconds * 10} do events.onUpdate(0.1) end")
                history = lambda: Path("history.txt").read_text()
                button = "events.onOverlayOpen() press = 'Apply to men nearby' events.onDraw() press = nil events.onOverlayClose()"
                lua.execute(button)
                # In the game's menus nothing happens.
                lua.execute("paused = true")
                wait(1)
                self.assertEqual(asked("a"), [])
                lua.execute("paused = false")
                # The nearest first. Those with the same look take turns, others need not wait.
                wait(1)
                self.assertEqual((asked("a"), asked("b"), asked("c")), (["Cycle"], [], ["Cycle"]))
                wait(5)
                self.assertEqual((asked("a"), asked("b"), asked("c")), (["Cycle", "x"], ["Cycle"], ["Cycle", "y"]))
                wait(5)
                self.assertEqual(asked("b"), ["Cycle", "x"])
                self.assertIn("search: note", history())
                self.assertIn("Applied to 3 men", history())
                # Nobody found is noted too, and so is a batch that a loaded save cuts off.
                lua.execute("nearby = {} hotkeys.apply_all()")
                self.assertEqual(history().count("search: note"), 2)
                lua.execute("nearby = { a } hotkeys.apply_all() keep, Game.GetPlayer = Game.GetPlayer, function() end events.onUpdate(0.1) Game.GetPlayer = keep")
                self.assertIn("stopped by loading, not finished: 1", history())
                self.assertEqual(len(lua.eval("watched")), 0)
                # Someone who does not react is sent back all the same, and reported. Someone can also disappear.
                lua.execute("a.asked, b.asked, c.asked, a.isStubborn, c.isGone = {}, {}, {}, true, true nearby = { a, c } hotkeys.apply_all()")
                wait(20)
                self.assertEqual((asked("a"), asked("c")), (["Cycle", "x"], []))
                self.assertIn("No reaction: 1", history())
                self.assertIn("Gone meanwhile: 1", history())
                # Without any news from the script, and if the way back is ignored once, he still gets his own look back.
                lua.execute("isSilent = true a.isStubborn, a.ignores, a.asked, nearby = nil, 1, {}, { a } hotkeys.apply_all()")
                wait(25)
                self.assertEqual((asked("a"), lua.eval("a.look")), (["Cycle", "x", "x"], "x"))
                lua.execute("isSilent = nil a.isStubborn = true")
                # Blocking changes everyone who wears that look, and only those.
                lua.execute("""a.isStubborn, c.isGone, a.asked, nearby, man = nil, nil, {}, { a, b, c }, a
                    hotkeys.exclude_look()""")
                wait(12)
                self.assertTrue(lua.eval("excludedLooks.x"))
                self.assertEqual((asked("a"), asked("b"), asked("c")), (["Cycle", "x"], ["Cycle", "x"], []))
                # In between he wears another look, but his own is the one to unblock.
                lua.execute("nearby = { a } hotkeys.exclude_look()")
                wait(1)
                self.assertEqual(lua.eval("a.look"), "between")
                lua.execute("hotkeys.exclude_look()")
                self.assertTrue(lua.eval("excludedLooks.x"))
                self.assertIsNone(lua.eval("excludedLooks.between"))
                wait(12)
                self.assertEqual(lua.eval("a.look"), "x")
                # The crosshair only, and someone who must be left alone.
                lua.execute("a.asked, nearby, a.reason = {}, { a, b }, 'another skeleton' hotkeys.rebuild_test()")
                wait(5)
                self.assertEqual(asked("a"), [])
                self.assertIn("Left alone: another skeleton", history())
            finally:
                os.chdir(previous)

    def test_the_man_in_the_crosshair_does_not_wait_for_the_others(self):
        previous = os.getcwd()
        with tempfile.TemporaryDirectory() as folder:
            os.chdir(folder)
            try:
                Path("settings.txt").write_text("logging=1\n")
                lua = LuaRuntime()
                lua.execute(STUBS)
                lua.execute((MOD / "init.lua").read_text(encoding="utf-8"))
                lua.execute("""events.onInit() events.onUpdate(0) nearby = {}
                    for index = 1, 30 do nearby[index] = newMan(index, 'look' .. index) end
                    hotkeys.apply_all() for _ = 1, 15 do events.onUpdate(0.1) end""")
                begun = lambda: lua.eval("(function() local count = 0 for _, who in ipairs(nearby) do if #who.asked > 0 then count = count + 1 end end return count end)()")
                self.assertEqual(begun(), 10)
                # All places are taken, and the last one in the list still begins at once. Nobody else does.
                lua.execute("for index, who in ipairs(nearby) do if #who.asked == 0 then man = who end end hotkeys.rebuild_test() for _ = 1, 3 do events.onUpdate(0.1) end")
                self.assertEqual((lua.eval("#man.asked"), begun()), (1, 11))
                # Only he gets another random choice.
                self.assertEqual(lua.eval("(function() local sum = 0 for _, who in ipairs(nearby) do sum = sum + (who.rolls or 0) end return sum * 10 + man.rolls end)()"), 11)
                # Everyone gets his turn, and nobody twice.
                lua.execute("for _ = 1, 400 do events.onUpdate(0.1) end")
                self.assertTrue(lua.eval("(function() for _, who in ipairs(nearby) do if #who.asked ~= 2 then return false end end return true end)()"))
                self.assertIn("Applied to 30 men", Path("history.txt").read_text())
            finally:
                os.chdir(previous)

    def test_a_new_run_replaces_the_last_one(self):
        previous = os.getcwd()
        # Pressed again while the first ten are on the way to the look in between, and while they get their own back.
        for seconds, turns in ((1.5, 1), (3.5, 2)):
            with tempfile.TemporaryDirectory() as folder:
                os.chdir(folder)
                try:
                    Path("settings.txt").write_text("logging=1\n")
                    lua = LuaRuntime()
                    lua.execute(STUBS)
                    lua.execute((MOD / "init.lua").read_text(encoding="utf-8"))
                    wait = lambda time: lua.execute(f"for _ = 1, {round(time * 10)} do events.onUpdate(0.1) end")
                    asked = lambda first, last: [lua.eval(f"#men[{index}].asked") for index in range(first, last + 1)]
                    lua.execute("""events.onInit() events.onUpdate(0) men, nearby = {}, {}
                        for index = 1, 40 do men[index] = newMan(index, 'look' .. index) end
                        for index = 1, 20 do nearby[index] = men[index] end hotkeys.apply_all()""")
                    wait(seconds)
                    self.assertEqual(asked(1, 20), [turns] * 10 + [0] * 10)
                    # V has moved on: 11 to 20 are out of reach, 21 to 40 are near.
                    lua.execute("nearby = {} for index = 1, 10 do nearby[index] = men[index] end for index = 21, 40 do nearby[#nearby + 1] = men[index] end hotkeys.apply_all()")
                    history = lambda: Path("history.txt").read_text()
                    self.assertIn("stopped by a new run, not finished: 20, applied before: 0", history())
                    self.assertIn("apply to all nearby: 30", history())
                    wait(60)
                    # Those on the way back may have the old settings, so they get another turn.
                    self.assertEqual(asked(1, 10), [2 * turns] * 10)
                    self.assertEqual(asked(11, 20), [0] * 10)
                    self.assertEqual(asked(21, 40), [2] * 20)
                    self.assertIn("Applied to 30 men", history())
                    self.assertEqual(len(lua.eval("watched")), 0)
                    self.assertTrue(lua.eval("men[1].look == 'look1' and men[10].look == 'look10'"))
                finally:
                    os.chdir(previous)

    def test_a_new_run_begins_with_the_nearest(self):
        previous = os.getcwd()
        with tempfile.TemporaryDirectory() as folder:
            os.chdir(folder)
            try:
                lua = LuaRuntime()
                lua.execute(STUBS)
                lua.execute((MOD / "init.lua").read_text(encoding="utf-8"))
                lua.execute("""events.onInit() events.onUpdate(0) nearby = {}
                    for index = 1, 30 do nearby[index] = newMan(index, 'look' .. index) end
                    hotkeys.apply_all() for _ = 1, 15 do events.onUpdate(0.1) end
                    Game.GetPlayer = function() return { GetWorldPosition = function() return { x = 1000, y = 0, z = 0 } end } end
                    for index, who in ipairs(nearby) do who.GetWorldPosition = function() return { x = index, y = 0, z = 0 } end end
                    hotkeys.apply_all()
                    for _ = 1, 100 do
                      events.onUpdate(0.1)
                      for index = 11, 30 do if not firstOne and #nearby[index].asked > 0 then firstOne = index end end
                    end""")
                self.assertEqual(lua.eval("firstOne"), 30)
            finally:
                os.chdir(previous)

    def test_models_without_all_tones_are_not_ticked_by_default(self):
        previous = os.getcwd()
        with tempfile.TemporaryDirectory() as folder:
            os.chdir(folder)
            try:
                line = "G\t%s\tmnb\\genitals\\%s.mesh\t952\t1x1x1\t%d\n"
                # The game's own with a single tone is not even listed, also if an older version had it ticked.
                Path("settings.txt").write_text("genitalsset=1\nflaccid=mnb\\genitals\\00.mesh\nflaccid=mnb\\genitals\\0b.mesh\n")
                Path("bodies.txt").write_text(line % ("the game's own", "00", 1) + line % ("Some mod", "0a", 1) + line % ("the game's own", "0b", 0))
                lua = LuaRuntime()
                lua.execute(STUBS)
                lua.execute((MOD / "init.lua").read_text(encoding="utf-8"))
                lua.execute("events.onInit() events.onUpdate(0) events.onOverlayOpen()")
                self.assertEqual([x for x in lua.eval("sentGenitals").values() if x.startswith("mark")], ["mark 1 flaccid"])
                lua.execute("tips = {} events.onDraw()")
                # Models with the same name are numbered.
                Path("bodies.txt").write_text((line % ("Mod (small)", "0c", 0)) * 2 + line % ("Mod (big)", "0d", 0))
                twins = LuaRuntime()
                twins.execute(STUBS)
                twins.execute((MOD / "init.lua").read_text(encoding="utf-8"))
                twins.execute("events.onInit() events.onUpdate(0) events.onOverlayOpen() events.onDraw()")
                self.assertLessEqual({"Mod", "small (1)", "small (2)", "big"}, set(twins.eval("texts").values()))
                self.assertFalse([x for x in lua.eval("sentGenitals").values() if "00.mesh" in x])
                self.assertIn("Some mod\n1x1x1 cm, 952 vertices\nDoes not have all skin tones", list(lua.eval("tips").values()))
                lua.execute("click = '##flaccid1' events.onDraw() click = nil")
                self.assertIn("mark 0 flaccid", list(lua.eval("sentGenitals").values()))
            finally:
                os.chdir(previous)

    def test_models_that_are_not_recommended(self):
        previous = os.getcwd()
        with tempfile.TemporaryDirectory() as folder:
            os.chdir(folder)
            try:
                Path("bodies.txt").write_text("G\tMorning and Night / shape 1\tmnb\\genitals\\51039db2343ded45.mesh\t900\t1x1x1\t0\t\t0\n"
                                              "G\tNaughty Wishes / soft\tmnb\\genitals\\9277ac7c8bc113c5.mesh\t900\t1x1x1\t0\t\t0\n")
                marks = lambda: [x for x in lua.eval("sentGenitals").values() if x.startswith("mark")]
                def start():
                    lua = LuaRuntime()
                    lua.execute(STUBS)
                    lua.execute((MOD / "init.lua").read_text(encoding="utf-8"))
                    lua.execute("events.onInit() events.onUpdate(0) events.onOverlayOpen()")
                    return lua
                lua = start()
                self.assertEqual(marks(), ["mark 1 flaccid"])
                # Whoever likes it can still use it, also after a restart.
                lua.execute("tips = {} click = '##erect1' events.onDraw() click = nil")
                self.assertEqual(marks(), ["mark 0 erect", "mark 1 flaccid"])
                self.assertEqual(len([x for x in lua.eval("tips").values() if "Not recommended" in x]), 1)
                lua = start()
                self.assertEqual(marks(), ["mark 0 erect", "mark 1 flaccid"])
                lua.execute("press = 'Recommended' events.onDraw() press = nil")
                self.assertEqual(marks(), ["mark 1 flaccid"])
            finally:
                os.chdir(previous)

    def test_skins_with_other_names(self):
        previous = os.getcwd()
        with tempfile.TemporaryDirectory() as folder:
            os.chdir(folder)
            try:
                Path("bodies.txt").write_text("G\tUsual\tmnb\\genitals\\0a.mesh\t900\t1x1x1\t0\t\t0\t\t\t\n"
                                              "G\tOther\tmnb\\genitals\\0b.mesh\t900\t1x1x1\t0\t\t0\t\t\ta,b,b,c,d,e\n")
                lua = LuaRuntime()
                lua.execute(STUBS)
                lua.execute((MOD / "init.lua").read_text(encoding="utf-8"))
                lua.execute("events.onInit() events.onUpdate(0) events.onOverlayOpen()")
                # In the order of the six tones, right after their model.
                self.assertEqual(list(lua.eval("sentGenitals").values())[1:],
                                 ["mnb\\genitals\\0b.mesh 900"] + ["skin 1 " + x for x in "abbcde"])
            finally:
                os.chdir(previous)

    def test_jiggle(self):
        previous = os.getcwd()
        with tempfile.TemporaryDirectory() as folder:
            os.chdir(folder)
            try:
                # The last model comes from a scan before 2.0.0, whose lines have no such field.
                # The K lines give the copies fitted to the two big bodies; the boxer one has no jiggle copy.
                Path("bodies.txt").write_text("G\tCan\tmnb\\genitals\\0a.mesh\t900\t1x1x1\t0\t\t0\t\tmnb\\genitals\\0a_d.mesh\n"
                                             "K\tmnb\\genitals\\0a.mesh\tman_big\\t0_000_mb_base__full.mesh\tmnb\\genitals\\0a_big.mesh\tmnb\\genitals\\0a_big_d.mesh\n"
                                             "K\tmnb\\genitals\\0a.mesh\tman_big\\t0_003_mb_boxer__full.mesh\tmnb\\genitals\\0a_boxer.mesh\t\n"
                                             "G\tCannot\tmnb\\genitals\\0b.mesh\t900\t1x1x1\t0\t\t0\t\t\n"
                                             "G\tOld\tmnb\\genitals\\0c.mesh\t900\t1x1x1\t0\t\t0\t\n")

                def start():
                    lua = LuaRuntime()
                    lua.execute(STUBS)
                    lua.execute((MOD / "init.lua").read_text(encoding="utf-8"))
                    lua.execute("events.onInit() events.onUpdate(0) events.onOverlayOpen()")
                    return lua
                lua = start()
                self.assertEqual(dict(lua.eval("dangles").items()), {"0a.mesh": "mnb\\genitals\\0a_d.mesh", "0b.mesh": "", "0c.mesh": ""})
                # The K lines reach the script: both big copies, and only the base one with a jiggle copy.
                self.assertEqual(dict(lua.eval("bigs").items()), {
                    "0a.mesh": "mnb\\genitals\\0a_big.mesh|mnb\\genitals\\0a_boxer.mesh|mnb\\genitals\\0a_big_d.mesh|",
                    "0b.mesh": "|||", "0c.mesh": "|||"})
                self.assertIs(lua.eval("jiggleSent"), True)
                # Only the model with a jiggle file has the badge, and the text says what the badge means.
                lua.execute("texts, badges = {}, {} ImGui.SmallButton = function(label) badges[#badges + 1] = label return false end events.onDraw()")
                self.assertEqual([x for x in lua.eval("badges").values() if x.startswith("jiggles")], ["jiggles##jiggles1"])
                self.assertEqual([x for x in lua.eval("badges").values() if x.startswith("big men")], ["big men##bigmen1"])
                self.assertTrue([x for x in lua.eval("texts").values() if x.startswith('Only the models marked "jiggles"')])
                lua.execute("tick = 'Enable jiggling##jiggle' events.onDraw() tick = nil")
                self.assertIs(lua.eval("jiggleSent"), False)
                # Remembered after a restart, and it can be turned on again.
                lua = start()
                self.assertIs(lua.eval("jiggleSent"), False)
                lua.execute("tick = 'Enable jiggling##jiggle' events.onDraw() tick = nil")
                self.assertIs(lua.eval("jiggleSent"), True)
                self.assertIs(start().eval("jiggleSent"), True)
                # Nothing can jiggle, for example after a scan with an older version.
                Path("bodies.txt").write_text("G\tOld\tmnb\\genitals\\0c.mesh\t900\t1x1x1\t0\t\t0\t\n")
                lua = start()
                lua.execute("texts = {} events.onDraw()")
                self.assertTrue([x for x in lua.eval("texts").values() if x.startswith("None of your models support this yet")])
            finally:
                os.chdir(previous)

    def test_every_variant_of_a_file_gets_the_copies_for_big_men(self):
        previous = os.getcwd()
        with tempfile.TemporaryDirectory() as folder:
            os.chdir(folder)
            try:
                path = "mnb\\genitals\\0a"
                Path("bodies.txt").write_text("".join("G\tBag %d\t%s.mesh\t900\t1x1x1\t0\t\t%d\n" % (n, path, n) for n in (1, 2, 4))
                                              + "G\tOther\tmnb\\genitals\\0b.mesh\t900\t1x1x1\t0\t\t0\n"
                                              + "K\t%s.mesh\tman_big\\t0_000_mb_base__full.mesh\t%s_big.mesh\n" % (path, path))
                lua = LuaRuntime()
                lua.execute(STUBS)
                lua.execute("sentBig = {} bridge.AddGenital = function(_, path, _, part, _, _, _, big0, big1) sentBig[#sentBig + 1] = part + 0 .. ' ' .. big0 .. '|' .. big1 end")
                lua.execute((MOD / "init.lua").read_text(encoding="utf-8"))
                lua.execute("events.onInit() events.onUpdate(0)")
                self.assertEqual(list(lua.eval("sentBig").values()), ["%d %s_big.mesh|" % (n, path) for n in (1, 2, 4)] + ["0 |"])
            finally:
                os.chdir(previous)

    def test_variants_and_recommended_choices(self):
        previous = os.getcwd()
        with tempfile.TemporaryDirectory() as folder:
            os.chdir(folder)
            try:
                bag = "mnb\\genitals\\bf13edcb7d1ecc09.mesh"
                lines = ["G\tBag 1\t" + bag + "\t6936\t7x23x15\t0\t\t1", "G\tBag 2\t" + bag + "\t6936\t7x23x15\t0\t\t2\tdp77\\own.mesh",
                         "G\tUnknown\tmnb\\genitals\\0c.mesh\t900\t1x1x1\t0\t\t0",
                         "G\tSenna\tmnb\\genitals\\5aed22d2d6a62a00.mesh\t940\t1x1x1\t1\t03_ca_senna\t0"]
                Path("bodies.txt").write_text("\n".join(lines) + "\n")
                marks = lambda: [x for x in lua.eval("sentGenitals").values() if x.startswith("mark")]
                def start():
                    lua = LuaRuntime()
                    lua.execute(STUBS)
                    lua.execute((MOD / "init.lua").read_text(encoding="utf-8"))
                    lua.execute("events.onInit() events.onUpdate(0) events.onOverlayOpen()")
                    return lua
                lua = start()
                self.assertEqual(marks(), ["mark 0 erect", "mark 1 erect", "mark 3 flaccid"])
                sent = list(lua.eval("sentGenitals").values())
                self.assertIn(bag + " 6936 part 1", sent)
                # The mod's own file is loaded, but the choice is remembered by shape.
                self.assertIn("dp77\\own.mesh 6936 part 2", sent)
                self.assertIn("mnb\\genitals\\5aed22d2d6a62a00.mesh 94003_ca_senna", sent)
                # One variant is unticked. The other keeps its tick, also after a restart.
                lua.execute("click = '##off1' events.onDraw() click = nil")
                self.assertEqual(marks(), ["mark 1 erect", "mark 3 flaccid"])
                lua = start()
                self.assertEqual(marks(), ["mark 1 erect", "mark 3 flaccid"])
                lua.execute("press = 'Recommended' events.onDraw() press = nil")
                self.assertEqual(marks(), ["mark 0 erect", "mark 1 erect", "mark 3 flaccid"])
            finally:
                os.chdir(previous)

    def test_pubic_hair(self):
        previous = os.getcwd()
        with tempfile.TemporaryDirectory() as folder:
            os.chdir(folder)
            try:
                fits = ["fit base.mesh mnb\\pubic\\aa_", "fit a.mesh mnb\\pubic\\bb_"]
                Path("bodies.txt").write_text(BODIES + "H\tbase.mesh\tmnb\\pubic\\aa_\nH\ta.mesh\tmnb\\pubic\\bb_\n")
                def start():
                    lua = LuaRuntime()
                    lua.execute(STUBS)
                    lua.execute((MOD / "init.lua").read_text(encoding="utf-8"))
                    lua.execute("events.onInit() events.onUpdate(0) events.onOverlayOpen()")
                    return lua
                sent = lambda: list(lua.eval("sentPubic").values())
                click = lambda kind, label: lua.execute(f"{kind} = '{label}' events.onDraw() {kind} = nil")
                lua = start()
                # The mode comes last, because the script then loads the files. The H lines do not end up in a body.
                self.assertEqual(sent(), fits + ["shape " + shape for shape in ("bush", "landing_strip", "chaplin", "heart", "lighting_bolt")] + ["mode 1"])
                for shape in ("Landing strip", "Chaplin", "Heart", "Lightning bolt"):
                    click("tick", shape + "##pubic")
                self.assertEqual(list(lua.eval("sentBodies").values())[-1], "reskin big.mesh z.mesh true")
                self.assertEqual(list(lua.eval("penisFiles").values()), ["g1.mesh", "g2.mesh"])
                # Each skin of average men is offered once.
                lua.execute("labels = {} events.onDraw()")
                self.assertEqual(sorted(x for x in lua.eval("labels") if "hairy" in x), ["Adonis (own skin)##hairy2", "RIPPED##hairy3", "The game's own##hairy1"])
                click("tick", "Adonis (own skin)##hairy2")
                self.assertEqual(sent(), fits + ["shape bush", "hairy 0", "mode 1"])
                # It does not depend on the mode for the others.
                click("click", "None##pubic")
                self.assertEqual(sent()[-2:], ["hairy 0", "mode 0"])
                click("tick", "Heart##pubic")
                click("tick", "Bush##pubic")
                lua = start()
                self.assertEqual(sent(), fits + ["shape heart", "hairy 0", "mode 0"])
                # Unticking every shape is remembered as well.
                click("tick", "Heart##pubic")
                lua = start()
                self.assertEqual(sent(), fits + ["hairy 0", "mode 0"])
                lua.execute("texts = {} events.onDraw()")
                self.assertIn("No shape is ticked, so the bush is used.", list(lua.eval("texts").values()))
                # Another penis model needs other files.
                lua.execute("sentPubic = {}")
                click("click", "##erect2")
                self.assertEqual(sent()[-1], "mode 0")
                lua.execute("sentPubic = {}")
                click("click", "Erect##penis")
                self.assertEqual(sent()[-1], "mode 0")
                lua.execute("events.onOverlayClose() pubicLook = 'lighting_bolt_black' hotkeys.show_info() texts = {} events.onDraw()")
                self.assertIn("lightning bolt black", list(lua.eval("texts").values()))
            finally:
                os.chdir(previous)

    def test_hairy_skins_are_ticked_by_default(self):
        previous = os.getcwd()
        with tempfile.TemporaryDirectory() as folder:
            os.chdir(folder)
            try:
                names = ["Adonis UV", "Adonis UV + UV MascV 4K Skin type1", "Atlas - UV + UV MascV 4K Skin type0", "Atlas - UV + UV MascV 4k Skin type3 no abs",
                         "New + 2b) Male Skin textures 8k-4k", "New + 3a) Male Skin textures 8k-4k hairless", "2b) Male Skin textures 8k-4k"]
                Path("bodies.txt").write_text("".join(f"B\t{name}\nP\t{i}.mesh\n" for i, name in enumerate(names)) + "H\t0.mesh\tmnb\\pubic\\aa_\n")
                def start():
                    lua = LuaRuntime()
                    lua.execute(STUBS)
                    lua.execute((MOD / "init.lua").read_text(encoding="utf-8"))
                    lua.execute("events.onInit() events.onUpdate(0) events.onOverlayOpen()")
                    return lua
                hairy = lambda: [x for x in lua.eval("sentPubic").values() if x.startswith("hairy")]
                lua = start()
                self.assertEqual(hairy(), ["hairy 1", "hairy 3", "hairy 4", "hairy 6"])
                # Unticking a default is remembered.
                lua.execute("labels = {} events.onDraw()")
                label = next(x for x in lua.eval("labels") if x.startswith("UV MascV 4K Skin type1##hairy"))
                lua.execute(f"tick = '{label}' events.onDraw() tick = nil")
                self.assertEqual(hairy(), ["hairy 3", "hairy 4", "hairy 6"])
                lua = start()
                self.assertEqual(hairy(), ["hairy 3", "hairy 4", "hairy 6"])
            finally:
                os.chdir(previous)

    def test_hairy_bodies_of_older_settings_become_skins(self):
        previous = os.getcwd()
        with tempfile.TemporaryDirectory() as folder:
            os.chdir(folder)
            try:
                names = ["Adonis", "Adonis + Furry", "Atlas + Furry", "Atlas + UV MascV 4k Skin type2", "Atlas + UV MascV 4k Skin type3", "Atlas + Other"]
                Path("bodies.txt").write_text("".join(f"B\t{name}\nP\t{i}.mesh\n" for i, name in enumerate(names)) + "H\t0.mesh\tmnb\\pubic\\aa_\n")
                # Ticked for one body is enough. Unticked, it is no longer a default.
                Path("settings.txt").write_text("pubicbodyoff=Adonis + Furry\npubicbody=Atlas + Furry\npubicbody=\npubicbody=Adonis\npubicbodyoff=Atlas + UV MascV 4k Skin type2\n")
                for _ in range(2):
                    lua = LuaRuntime()
                    lua.execute(STUBS)
                    lua.execute((MOD / "init.lua").read_text(encoding="utf-8"))
                    lua.execute("events.onInit() events.onUpdate(0) events.onOverlayOpen()")
                    self.assertEqual([x for x in lua.eval("sentPubic").values() if x.startswith("hairy")],
                                     ["hairy -1", "hairy 0", "hairy 1", "hairy 2", "hairy 4"])
                    lua.execute("click = 'All men##pubic' events.onDraw() click = nil")
                    self.assertNotIn("pubicbody", Path("settings.txt").read_text())
            finally:
                os.chdir(previous)

    def test_the_line_at_the_bottom_says_when_men_are_outdated(self):
        previous = os.getcwd()
        with tempfile.TemporaryDirectory() as folder:
            os.chdir(folder)
            try:
                Path("bodies.txt").write_text(BODIES + "H\tbase.mesh\tmnb\\pubic\\aa_\n")
                Path("settings.txt").write_text("logging=1\nshares=0,0,0\n")
                lua = LuaRuntime()
                lua.execute(STUBS)
                lua.execute((MOD / "init.lua").read_text(encoding="utf-8"))
                lua.execute("events.onInit() events.onUpdate(0) events.onOverlayOpen()")
                def outdated(code=""):
                    lua.execute(code + " click, tick, press = nil, nil, nil texts = {} events.onDraw()")
                    return "Changed. Men nearby still look as before." in list(lua.eval("texts").values())
                self.assertFalse(outdated())
                # What only shows on naked men changes nobody while there are none.
                self.assertFalse(outdated("click = 'Erect##penis' events.onDraw()"))
                self.assertTrue(outdated("slide, slideOn = 33, '##share3' events.onDraw() slide, slideOn = nil, nil"))
                self.assertEqual(lua.eval("shares"), "0,0,33")
                self.assertFalse(outdated("press = 'Apply to men nearby' events.onDraw()"))
                self.assertTrue(outdated("click = 'Mixed##penis' events.onDraw()"))
                # After loading everyone is built anew.
                self.assertFalse(outdated("keep, Game.GetPlayer = Game.GetPlayer, function() end events.onUpdate(0) Game.GetPlayer = keep"))
                self.assertTrue(outdated("tick = 'Own skin##average0' events.onDraw()"))
                # In the main menu there is a player, but nobody nearby.
                self.assertFalse(outdated("isMainMenu = true tick = 'Own skin##average0' events.onDraw()"))
                self.assertNotIn("New men get the settings by themselves.", list(lua.eval("texts").values()))
                # So there is no button either.
                searches = lambda: Path("history.txt").read_text().count("search: note")
                before = searches()
                lua.execute("press = 'Apply to men nearby' events.onDraw() events.onUpdate(0) isMainMenu, press = nil, nil")
                self.assertEqual(searches(), before)
                self.assertTrue(outdated("tick = 'Own skin##average0' events.onDraw()"))
                self.assertFalse(outdated("press = 'Apply to men nearby' events.onDraw() events.onUpdate(0)"))
                self.assertEqual(searches(), before + 1)
                self.assertTrue(outdated("tick = 'Own skin##average0' events.onDraw()"))
                # Each tab works alone and with everything folded.
                lua.execute("""closed = setmetatable({}, { __index = function() return true end })
                    for _, name in ipairs({ 'Settings', 'Average men', 'Big men', 'Sexy pants', 'Nudity', 'Characters' }) do tab = name events.onDraw() end""")
                # While men are being changed, it shows how many are left.
                lua.execute("nearby = { newMan(1, 'x') } hotkeys.apply_all()")
                self.assertFalse(outdated())
                self.assertIn("1 left", list(lua.eval("texts").values()))
            finally:
                os.chdir(previous)

    def test_all_or_none_of_a_body_and_the_warning_about_dressed_men(self):
        previous = os.getcwd()
        with tempfile.TemporaryDirectory() as folder:
            os.chdir(folder)
            try:
                Path("bodies.txt").write_text("B\tAdonis\nP\ta.mesh\nB\tAdonis + Skin\nP\tb.mesh\nB\tAtlas\nP\tc.mesh\n"
                                              "S\tSkin\nR\tx.mesh\ty.mesh\t0\nR\tbig.mesh\tz.mesh\t1\nS\tOther\nR\tx.mesh\tw.mesh\t0\nR\tbig.mesh\tv.mesh\t1\n")
                Path("settings.txt").write_text("logging=1\nclothing=0\n" + "".join(f"knownbody={name}\n" for name in ("Adonis", "Adonis + Skin", "Atlas", "Skin", "Other")))
                lua = LuaRuntime()
                lua.execute(STUBS)
                lua.execute((MOD / "init.lua").read_text(encoding="utf-8"))
                lua.execute("events.onInit() events.onUpdate(0) events.onOverlayOpen()")
                on = lambda: sorted(name for name, value in lua.eval("chosen").items() if value)
                def press(label):
                    lua.execute("sentPubic = {} press = ... events.onDraw() press = nil texts = {} events.onDraw()", label)
                    return [text for text in lua.eval("texts").values() if text.startswith("Nobody is undressed")]
                # Skins on the game's own body are for dressed men too.
                self.assertFalse(press("All##averageThe game's body"))
                self.assertEqual(on(), ["average 3", "average 4", "big -1"])
                # The files are loaded once, not for every entry.
                self.assertEqual([x for x in lua.eval("sentPubic").values()].count("mode 1"), 1)
                self.assertTrue(press("All##averageAdonis"))
                self.assertEqual(on(), ["average 0", "average 1", "average 3", "average 4", "big -1"])
                press("All##bigThe game's body")
                press("None##averageThe game's body")
                self.assertEqual(on(), ["average 0", "average 1", "big 3", "big 4"])
                lua.execute("slide, slideOn = 40, '##share4' events.onDraw() slide, slideOn = nil, nil")
                self.assertFalse(press("nothing"))
                self.assertEqual(lua.eval("shares"), "20,20,20")
                # Without any, the game's own comes back. Pressed again, nothing happens.
                press("None##averageAdonis")
                self.assertEqual(on(), ["average -1", "big 3", "big 4"])
                size = Path("history.txt").stat().st_size
                press("None##averageAdonis")
                self.assertEqual((on(), Path("history.txt").stat().st_size), (["average -1", "big 3", "big 4"], size))
                # One entry needs no buttons.
                press("All##averageAtlas")
                self.assertEqual(on(), ["average -1", "big 3", "big 4"])
            finally:
                os.chdir(previous)

    def test_pants_from_mods(self):
        previous = os.getcwd()
        with tempfile.TemporaryDirectory() as folder:
            os.chdir(folder)
            try:
                Path("bodies.txt").write_text(BODIES + "W\tundies_boxer\tBoxer (Undies)\tboxer classic\tflat.mesh\t0\tblack,red\nV\tflat.mesh\tadonis.mesh\tflat_a.mesh\n"
                                              "W\tundies_boxer\tBoxer (Undies)\tboxer classic\tfull.mesh\t1\tblack,red\nV\tfull.mesh\tadonis.mesh\tfull_a.mesh\n"
                                              "W\tx\\rave\tRave (Mod)\trave\trave.mesh\t\tpink\n"
                                              "W\tundies_jock\tJockstrap (Undies)\tjock classic\tjock.mesh\t\tblack\t1\n")
                def start(settings=None):
                    if settings is not None: Path("settings.txt").write_text(settings)
                    lua = LuaRuntime()
                    lua.execute(STUBS)
                    lua.execute((MOD / "init.lua").read_text(encoding="utf-8"))
                    lua.execute("events.onInit() events.onUpdate(0) events.onOverlayOpen() events.onDraw()")
                    return lua, lambda: [(x["path"], x["colour"]) for x in lua.eval("garments").values() if x["path"] in ("flat.mesh", "full.mesh", "rave.mesh", "jock.mesh")]
                lua, sent = start()
                tick = lambda label: lua.execute(f"tick = '{label}' events.onDraw() tick = nil")
                # On at first, with a bulge. What comes in one form only is always there.
                self.assertEqual(sent(), [("full.mesh", "black"), ("full.mesh", "red"), ("rave.mesh", "pink")])
                self.assertEqual(list(lua.eval("fits").values()), ["full.mesh adonis.mesh full_a.mesh"])
                # They come after the game's nine categories, one for each entry.
                self.assertEqual({x["category"] for x in lua.eval("garments").values() if x["path"] in ("full.mesh", "rave.mesh")}, {10, 11})
                # Pants with an open fly are marked NSFW and off at first.
                self.assertIn("Jockstrap (Undies) (NSFW)##garments", list(lua.eval("labels")))
                tick("With bulge##garments")
                self.assertEqual(sent(), [("flat.mesh", "black"), ("flat.mesh", "red"), ("rave.mesh", "pink")])
                tick("Boxer (Undies)##garments")
                self.assertEqual(sent(), [("rave.mesh", "pink")])
                self.assertEqual(list(lua.eval("fits").values()), [])
                lua, sent = start()
                self.assertEqual(sent(), [("rave.mesh", "pink")])
                tick("Boxer (Undies)##garments")
                self.assertEqual(sent()[0], ("flat.mesh", "black"))
                lua.execute("trousers, trouserColour = 'full_a.mesh', 'red' texts = {} hotkeys.show_info() events.onDraw()")
                self.assertIn("Pants boxer classic, red, with bulge, version for his body Category Boxer (Undies) Penis", " ".join(lua.eval("texts").values()))
                # On its own: off at first, on after the tick, and the flag reaches the game only for these pieces.
                lua, sent = start()
                self.assertNotIn("jock.mesh", [x[0] for x in sent()])
                tick("Jockstrap (Undies) (NSFW)##garments")
                self.assertIn(("jock.mesh", "black"), sent())
                self.assertTrue([x for x in lua.eval("garments").values() if x["path"] == "jock.mesh" and x["open"]])
                self.assertFalse([x for x in lua.eval("garments").values() if x["path"] != "jock.mesh" and x["open"]])
                lua.execute("trousers, trouserColour = 'jock.mesh', 'black' texts = {} hotkeys.show_info() events.onDraw()")
                self.assertIn("Pants jock classic, black, open fly Category Jockstrap (Undies) Penis", " ".join(lua.eval("texts").values()))
                # Models, mode and jiggling show on him although nobody is naked, pubic hair does not.
                outdated = lambda: "Changed. Men nearby still look as before." in list(lua.eval("texts").values())
                def after(label):
                    lua.execute("press = 'Apply to men nearby' events.onDraw() press = nil texts = {} events.onDraw()")
                    self.assertFalse(outdated())
                    tick(label)
                    lua.execute("texts = {} events.onDraw()")
                    return outdated()
                self.assertTrue(after("Enable jiggling##jiggle"))
                # The choice is kept, also while the mod is missing.
                lua, sent = start()
                self.assertIn(("jock.mesh", "black"), sent())
                tick("Jockstrap (Undies) (NSFW)##garments")
                self.assertNotIn(("jock.mesh", "black"), sent())
                self.assertFalse(after("Enable jiggling##jiggle"))
                lua, sent = start()
                self.assertNotIn(("jock.mesh", "black"), sent())
                # Found by a later scan, when there are settings that do not know it: off as well, unlike other pants.
                lua, sent = start("clothesset=1\n")
                self.assertNotIn(("jock.mesh", "black"), sent())
                self.assertIn(("rave.mesh", "pink"), sent())
                lua, sent = start("clothesset=1\nclotheson=undies_jock\n")
                self.assertIn(("jock.mesh", "black"), sent())
            finally:
                os.chdir(previous)

    def test_shares(self):
        previous = os.getcwd()
        with tempfile.TemporaryDirectory() as folder:
            os.chdir(folder)
            try:
                def start(settings=None):
                    if settings is not None:
                        Path("settings.txt").write_text(settings)
                    lua = LuaRuntime()
                    lua.execute(STUBS)
                    lua.execute((MOD / "init.lua").read_text(encoding="utf-8"))
                    lua.execute("events.onInit() events.onUpdate(0) events.onOverlayOpen() events.onDraw()")
                    return lua
                self.assertEqual(start().eval("shares"), "50,50,0")
                # The one choice of older versions. Nonsense is ignored.
                for saved, expected in (("clothing=0", "0,0,0"), ("clothing=1", "100,0,0"), ("clothing=2", "0,100,0"), ("clothing=3", "0,0,100"),
                                        ("shares=10,20,30", "10,20,30"), ("shares=90,20,30", "50,50,0"), ("shares=x", "50,50,0")):
                    self.assertEqual(start(saved + "\n").eval("shares"), expected)
                lua = start("logging=1\nshares=20,40,10\n")
                def slide(index, value, held=False):
                    lua.execute(f"slide, slideOn, isHeld = {value}, '##share{index}', {str(held).lower()} events.onDraw() slide, slideOn = nil, nil")
                    return lua.eval("shares")
                # Together they are always 100, with the last one for the unaltered. The others keep their proportion.
                self.assertEqual(slide(3, 40), "13,27,40")
                self.assertEqual(slide(4, 60), "7,13,20")
                self.assertEqual(slide(4, 0), "18,32,50")
                self.assertEqual(slide(3, 0), "36,64,0")
                # While the slider is held, moving back restores the others. Saved once, at the end.
                lua = start("logging=1\nshares=20,40,10\n")
                size = Path("history.txt").stat().st_size
                self.assertEqual(slide(1, 90, True), "90,5,1")
                self.assertEqual(slide(1, 20, True), "20,40,10")
                # From 100 they start afresh, all the same.
                self.assertEqual(slide(4, 100, True), "0,0,0")
                self.assertEqual(slide(4, 40, True), "20,20,20")
                self.assertEqual(slide(4, 25, True), "25,25,25")
                self.assertEqual(Path("history.txt").stat().st_size, size)
                lua.execute("isHeld = false texts = {} events.onDraw()")
                self.assertIn("shares=25,25,25\n", Path("settings.txt").read_text())
                # Closing the overlay in the middle of it saves as well.
                slide(1, 40, True)
                lua.execute("events.onOverlayClose()")
                self.assertIn("shares=40,20,20\n", Path("settings.txt").read_text())
                lua.execute("events.onOverlayOpen() isHeld = false")
                for index in (1, 2, 3, 4):
                    for value in range(0, 101, 7):
                        now = [int(x) for x in slide(index, value).split(",")]
                        now.append(100 - sum(now))
                        self.assertGreaterEqual(min(now), 0)
                        self.assertEqual(now[index - 1], value)
            finally:
                os.chdir(previous)

    def test_sexy_clothes(self):
        previous = os.getcwd()
        with tempfile.TemporaryDirectory() as folder:
            os.chdir(folder)
            try:
                def start():
                    lua = LuaRuntime()
                    lua.execute(STUBS)
                    lua.execute((MOD / "init.lua").read_text(encoding="utf-8"))
                    lua.execute("events.onInit() events.onUpdate(0) events.onOverlayOpen() events.onDraw()")
                    return lua, lambda: [dict(x) for x in lua.eval("garments").values()]
                # At first: hot pants, skinny pants, joggers and slim pants.
                lua, sent = start()
                self.assertEqual({x["category"] for x in sent()}, {1, 4, 5, 6})
                lua.execute("press = 'All##garments' events.onDraw() press = nil")
                # All of them stay on after a restart.
                lua, sent = start()
                # One entry per item of V: 25 shorts and 50 trousers.
                average = [x for x in sent() if not x["isBig"]]
                self.assertEqual(len(average), 75)
                self.assertEqual(len({(x["path"], x["colour"], x["mask"]) for x in average}), 75)
                self.assertEqual({x["category"] for x in average}, set(range(1, 10)))
                self.assertEqual({x["category"] for x in sent() if x["isBig"]}, {1, 2, 4, 8})
                for x in sent():
                    self.assertRegex(x["path"], r"_mb_" if x["isBig"] else r"_pma_")
                    self.assertEqual(x["hides"] & ~56, 0)
                    # Hiding the hips under these leaves a hole below the buttocks.
                    if "latino" in x["path"] or "small" in x["path"]:
                        self.assertEqual(x["hides"], 0)
                self.assertIn("Hot pants##garments", list(lua.eval("labels")))
                lua.execute("slide, slideOn = 0, '##share2' events.onDraw() slide, slideOn, labels = nil, nil, {} events.onDraw()")
                # The list has a tab of its own, and can be set up before anyone wears them.
                self.assertIn("Hot pants##garments", list(lua.eval("labels")))
                lua.execute("tab, labels = 'Settings', {} events.onDraw() tab = nil")
                self.assertNotIn("Hot pants##garments", list(lua.eval("labels")))
                hinted = lambda: any(text.startswith("Nobody wears sexy pants") for text in lua.eval("texts").values())
                lua.execute("texts = {} events.onDraw()")
                self.assertTrue(hinted())
                lua.execute("slide, slideOn = 20, '##share2' events.onDraw() slide, slideOn, texts = nil, nil, {} events.onDraw()")
                self.assertFalse(hinted())
                tick = lambda label: lua.execute(f"tick = '{label}' events.onDraw() tick = nil texts = {{}} events.onDraw()")
                tick("Hot pants##garments")
                self.assertNotIn(1, {x["category"] for x in sent()})
                # The files are loaded by SetShares, so it has to come after the list.
                self.assertTrue(lua.eval("garmentsDone"))
                tick("Barefoot##garments")
                self.assertTrue(lua.eval("bare"))
                # Kept for the next start.
                lua, sent = start()
                self.assertEqual({x["category"] for x in sent()}, set(range(2, 10)))
                self.assertTrue(lua.eval("bare"))
                lua.execute("press = 'None##garments' events.onDraw() press = nil texts = {} events.onDraw()")
                self.assertEqual(sent(), [])
                self.assertIn("Nothing is ticked, so men are only topless.", list(lua.eval("texts").values()))
                lua.execute("tick = 'Cargo pants##garments' events.onDraw() tick = nil texts = {} events.onDraw()")
                self.assertIn("Nothing ticked fits big men, so they are only topless.", list(lua.eval("texts").values()))
                lua.execute("press = 'All##garments' events.onDraw() press = nil")
                self.assertEqual({x["category"] for x in sent()}, set(range(1, 10)))
                lua.execute("trousers, trouserColour = garments[1].path, 'latex_pink' texts = {} hotkeys.show_info() events.onDraw()")
                shown = " ".join(lua.eval("texts").values())
                self.assertIn("Pants Shorts_01_rich_01, latex_pink Category Hot pants Penis", shown)
                lua.execute("hotkeys.show_info() trousers, trouserColour = 'base\\\\l1_001_ma_x.mesh', 'blue' texts = {} hotkeys.show_info() events.onDraw()")
                self.assertIn("Pants his own: l1_001_ma_x.mesh, blue Penis", " ".join(lua.eval("texts").values()))
            finally:
                os.chdir(previous)

    def test_the_last_scan(self):
        previous = os.getcwd()
        with tempfile.TemporaryDirectory() as folder:
            os.chdir(folder)
            try:
                def start():
                    lua = LuaRuntime()
                    lua.execute(STUBS)
                    lua.execute((MOD / "init.lua").read_text(encoding="utf-8"))
                    lua.execute("events.onInit() events.onUpdate(0) events.onOverlayOpen() tab = 'Settings' events.onDraw()")
                    return lua, list(lua.eval("texts").values())
                lua, texts = start()
                self.assertIn("Your mods have not been scanned yet", texts)
                self.assertTrue(any("very limited way" in text for text in texts), texts)
                self.assertIn("Looking for the scanner ...", texts)
                Path("bodies.txt").write_text(BODIES)
                Path("scanner status.txt").write_text("beat=1\nscanned=2026-12-29 20:00\n")
                lua, texts = start()
                lua.execute("events.onUpdate(0.6) texts = {} events.onDraw()")
                texts = list(lua.eval("texts").values())
                for text in ("Last scan: 2026-12-29 20:00", "Bodies and skins for average men: 2", "Skins for big men: 1", "Penis models: 2", "Types of pants from mods: 0"):
                    self.assertIn(text, texts)
                self.assertFalse(any("very limited way" in text for text in texts), texts)
                # Below the settings, not above.
                self.assertGreater(texts.index("Scanning for available and usable mods"), texts.index("Distance"))
            finally:
                os.chdir(previous)

    def test_the_scanner(self):
        previous = os.getcwd()
        with tempfile.TemporaryDirectory() as folder:
            os.chdir(folder)
            try:
                request, state, beat = Path("scanner request.txt"), Path("scanner status.txt"), [0]

                def report(**values):
                    beat[0] += 1
                    lines = {"beat": beat[0], "id": "", "phase": "ready", "stage": "", "current": 0, "total": 0, "last": "", "message": "",
                             "installed": "nothing new", "next": 0, **values}
                    state.write_bytes(("".join(f"{key}={value}\r\n" for key, value in lines.items()) + "found=Vortex\tH:\\M\u00f6ds\r\n").encode("utf-8"))

                def draw(before=""):
                    lua.execute("texts, labels = {}, {} events.onUpdate(0.6) " + before + " events.onDraw() press, typed, tick = nil, nil, nil")
                    return list(lua.eval("texts").values())

                def start():
                    lua = LuaRuntime()
                    lua.execute(STUBS)
                    lua.execute((MOD / "init.lua").read_text(encoding="utf-8"))
                    lua.execute("events.onInit() events.onOverlayOpen() tab = 'Settings'")
                    return lua

                lua = start()
                report()
                missing = 'The scanner is not running. Check that RED4ext is installed, then restart the game.'
                # A status that never changes is left from an earlier session.
                for _ in range(12):
                    texts = draw()
                self.assertIn(missing, texts)
                self.assertIn("The scanner is missing", texts)
                report()
                self.assertNotIn(missing, draw())
                # The separate scanner of the first version.
                old = 'Please uninstall the separate "Spicy Male NPC Scanner". This mod now contains it.'
                self.assertNotIn(old, draw())
                report(old=1)
                self.assertIn(old, draw())
                report(old=0)
                self.assertNotIn(old, draw())
                self.assertIs(lua.eval("labels['H:\\\\M\u00f6ds  (Vortex)##folder1']"), True)
                draw("""typed = ' "D:\\\\more mods" ' press = 'Add folder'""")
                draw("press = 'Scan now'")
                lines = request.read_text("utf-8").splitlines()
                self.assertEqual((lines[0], lines[2:]), ("scan", ["folder=H:\\M\u00f6ds", "folder=D:\\more mods"]))
                number = lines[1].split("=")[1]
                request.unlink()
                # Not a second time before the answer comes.
                report()
                draw("press = 'Scan now'")
                self.assertFalse(request.exists())
                report(id=number, phase="scanning", stage="Pants", current=3, total=2, last="Pants: Boxer")
                texts = draw("press = 'Cancel##scan'")
                self.assertIn("Pants", texts)
                self.assertIn("Pants: Boxer", texts)
                self.assertEqual(request.read_text("utf-8").split(), ["cancel"])
                request.unlink()
                report(id=number, phase="failed", message="50% (of it) is damaged", installed="failed: in use")
                texts = draw()
                self.assertIn("The scan failed: 50% (of it) is damaged", texts)
                self.assertIn("The last result could not be installed when the game started: in use", texts)
                report(id=number, phase="done", message="restart\t12", next=1)
                self.assertIn("Restart the game to finish the scan", draw())
                self.assertIn("The new scan is ready. Restart the game to use it.", draw("tick = 'H:\\\\M\u00f6ds  (Vortex)##folder1'"))
                # The choice of folders stays, also in the main menu without a game.
                lua = start()
                report()
                draw()
                report()
                draw("available = false press = 'Scan now'")
                self.assertEqual(request.read_text("utf-8").splitlines()[2:], ["folder=D:\\more mods"])
                # Without an answer for some seconds, the DLL is gone.
                lua.execute("available = true")
                for _ in range(12):
                    texts = draw()
                self.assertIn(missing, texts)
            finally:
                os.chdir(previous)

    def test_models_added_by_a_later_scan(self):
        """They get their default, but nothing the user has unticked comes back."""
        first = "G\tthe game's own\tmnb\\genitals\\aa.mesh\t476\t1x1x1\nG\tthe game's own (big)\tmnb\\genitals\\ab.mesh\t476\t1x1x1\n"
        added = first + "G\tClouds\tmnb\\genitals\\218b727baaeff9cc.mesh\t84112\t1x1x1\n"
        def start(lua):
            lua.execute(STUBS)
            lua.execute((MOD / "init.lua").read_text(encoding="utf-8"))
            lua.execute("events.onInit() events.onUpdate(0)")
            return [x for x in lua.eval("sentGenitals").values() if x.startswith("mark")]
        previous = os.getcwd()
        with tempfile.TemporaryDirectory() as folder:
            os.chdir(folder)
            try:
                Path("bodies.txt").write_text(first, encoding="utf-8")
                self.assertEqual(start(LuaRuntime()), ["mark 0 flaccid", "mark 1 flaccid"])
                saved = Path("settings.txt").read_text()
                # The game's own bodies are only active because nothing else is.
                self.assertNotIn("average=", saved)
                Path("settings.txt").write_text(saved.replace("flaccid=mnb\\genitals\\ab.mesh\n", ""))
                Path("bodies.txt").write_text(added, encoding="utf-8")
                self.assertEqual(start(LuaRuntime()), ["mark 0 flaccid", "mark 2 erect"])
                self.assertEqual(start(LuaRuntime()), ["mark 0 flaccid", "mark 2 erect"])
                # Somebody who wants none keeps none, and settings of older versions are not touched.
                Path("settings.txt").write_text("genitalsset=1\nknownmodel=mnb\\genitals\\aa.mesh\n")
                self.assertEqual(start(LuaRuntime()), [])
                Path("settings.txt").write_text("genitalsset=1\nflaccid=mnb\\genitals\\aa.mesh\n")
                self.assertEqual(start(LuaRuntime()), ["mark 0 flaccid"])
            finally:
                os.chdir(previous)

    def test_removing_what_is_not_ticked(self):
        previous = os.getcwd()
        with tempfile.TemporaryDirectory() as folder:
            os.chdir(folder)
            try:
                request, state = Path("scanner request.txt"), Path("scanner status.txt")
                bag = "G\tBag, variant %d\tmnb\\genitals\\g3.mesh\t900\t1x1x1\t0\t\t%d\t\t\t\n"
                Path("bodies.txt").write_text(BODIES + bag % (1, 1) + bag % (2, 2) + "G\tOther\tmnb\\genitals\\g4.mesh\t900\t1x1x1\n"
                    "G\tthe game's own (hidden)\tmnb\\genitals\\g5.mesh\t900\t1x1x1\t1\t\t0\n"
                    "W\tundies_boxer\tBoxer (Undies)\tclassic\tflat.mesh\t0\tblack\t\nW\topen\tKurt\tkurt\tkurt.mesh\t\tblack\t1\n"
                    "S\tOutfit\nR\tx.mesh\tv.mesh\t0\nS\tUnused\nR\tx.mesh\tw.mesh\t0\n")
                Path("settings.txt").write_text("average=Adonis\nbig=RIPPED\ngenitalsset=1\nerect=mnb\\genitals\\g3.mesh|2\n"
                                                + "".join(f"knownbody={name}\n" for name in ("Adonis", "RIPPED", "Outfit", "Unused")))
                # A saved outfit needs what it consists of, ticked or not.
                Path("outfits.txt").write_text("look_9\t2\tOutfit\tg4.mesh\t0\t\t0\n")

                def start():
                    lua = LuaRuntime()
                    lua.execute(STUBS)
                    lua.execute((MOD / "init.lua").read_text(encoding="utf-8"))
                    lua.execute("events.onInit() events.onUpdate(0) events.onOverlayOpen()")
                    return lua

                def draw(before="", **values):
                    draw.beat += 1
                    lines = {"beat": draw.beat, "id": "", "phase": "ready", "message": "", "next": 0, "size": 1600, **values}
                    state.write_text("".join(f"{key}={value}\n" for key, value in lines.items()))
                    lua.execute("texts = {} events.onUpdate(0.6) " + before + " events.onDraw() press = nil")
                    return list(lua.eval("texts").values())
                draw.beat = 0
                lua = start()
                draw()
                self.assertIn("Size of the copies: 1600 MB", draw())
                draw("press = 'Remove what is not ticked'")
                question = "Remove from the copies: 1 bodies and skins, 2 penis models, 1 types of pants? Your mods are not changed. To get them back, scan again."
                self.assertIn(question, draw())
                draw("press = 'No##shrink'")
                self.assertNotIn(question, draw())
                self.assertFalse(request.exists())
                draw("press = 'Remove what is not ticked'")
                draw("press = 'Yes, remove them##shrink'")
                lines = request.read_text().splitlines()
                self.assertEqual((lines[0], lines[1][:3], sorted(lines[2:])), ("shrink", "id=", [
                    "body=Adonis", "body=Outfit", "body=RIPPED", "model=mnb\\genitals\\g3.mesh", "model=mnb\\genitals\\g4.mesh", "model=mnb\\genitals\\g5.mesh", "pants=undies_boxer"]))
                request.unlink()
                number = lines[1][3:]
                texts = draw(id=number, task="shrink", phase="done", message="restart\t4", next=1)
                self.assertIn("The smaller archive is ready. Restart the game to use it.", texts)
                self.assertNotIn("Size of the copies: 1600 MB", texts)
                self.assertIn("The archive could not be made smaller: disk full", draw(id=number, task="shrink", phase="failed", message="disk full"))
                # Afterwards the rest is still listed, but the script does not get it.
                Path("bodies.txt").write_text("B\tAdonis\nP\ta.mesh\nX\tB\tAtlas\nX\tS\tUnused\t1\t0\nX\tS\tFor all\t1\t1\nX\tG\tBig one\nX\tW\topen\tKurt\n")
                lua = start()
                self.assertEqual([x for x in lua.eval("sentBodies").values()], ["body Adonis", "mesh a.mesh"])
                self.assertEqual(len(lua.eval("sentGenitals")), 0)
                draw()
                texts = draw("headers = {}")
                headers = [x for x in lua.eval("headers").values() if x.startswith("Removed")]
                self.assertEqual(headers, ["Removed to save space  (3)###removedaverage", "Removed to save space  (1)###removedbig",
                                           "Removed to save space  (1)###removedpants", "Removed to save space  (1)###removedmodels"])
                self.assertIn("Removed to save space: 5", texts)
                self.assertFalse(any("very limited way" in text for text in texts))
                self.assertIn("To save disk space, untick what you do not want in the other tabs. Then it can be removed from the copies here.", texts)
                # Even with nothing left it is not as if there had been no scan.
                Path("bodies.txt").write_text("X\tB\tAtlas\nX\tG\tBig one\n")
                lua = start()
                self.assertFalse(any("very limited way" in text for text in draw()))
            finally:
                os.chdir(previous)

    def test_bodies_are_ticked_at_first(self):
        """And so are those a later scan adds, unless the user has picked some."""
        one = "B\tAdonis\nP\ta.mesh\nS\tSkin\nR\tx.mesh\ty.mesh\t0\nR\tbig.mesh\tz.mesh\t1\n"
        two = one + "S\tNew\nR\tx.mesh\tw.mesh\t0\nR\tbig.mesh\tv.mesh\t1\n"
        previous = os.getcwd()
        with tempfile.TemporaryDirectory() as folder:
            os.chdir(folder)
            try:
                def start(bodies, settings=None):
                    Path("bodies.txt").write_text(bodies)
                    if settings is not None:
                        Path("settings.txt").write_text(settings)
                    lua = LuaRuntime()
                    lua.execute(STUBS)
                    lua.execute((MOD / "init.lua").read_text(encoding="utf-8"))
                    lua.execute("events.onInit() events.onUpdate(0)")
                    return sorted(name for name, on in lua.eval("chosen").items() if on)
                every = ["average 0", "average 1", "average 2", "big 1", "big 2"]
                # Before the first scan, with settings saved then.
                self.assertEqual(start("", "average=\nbig=\n"), ["average -1", "big -1"])
                self.assertEqual(start(one), ["average 0", "average 1", "big 1"])
                self.assertEqual(start(two), every)
                self.assertEqual(start(two), every)
                known = "knownbody=Adonis\nknownbody=Skin\n"
                # One is not ticked for average men, but all are for big men.
                self.assertEqual(start(two, known + "average=Adonis\nbig=Skin\n"), ["average 0", "big 1", "big 2"])
                self.assertEqual(start(two, known + "average=\nbig=\n"), ["average -1", "big -1"])
                # The game's own in the mix stays there.
                self.assertEqual(start(two, known + "average=\nbig=\nbig=Skin\n"), ["average -1", "big -1", "big 1", "big 2"])
                # A choice of an older version, which does not say what was there.
                self.assertEqual(start(two, "average=Adonis\nbig=\n"), ["average 0", "big 1", "big 2"])
            finally:
                os.chdir(previous)

    def test_the_history_stays_short(self):
        previous = os.getcwd()
        with tempfile.TemporaryDirectory() as folder:
            os.chdir(folder)
            try:
                lines = [f"entry {i:06}" for i in range(60000)]
                for count in (30000, 60000):
                    Path("history.txt").write_text("\n".join(lines[:count]) + "\n")
                    lua = LuaRuntime()
                    lua.execute(STUBS)
                    lua.execute((MOD / "init.lua").read_text(encoding="utf-8"))
                    lua.execute("events.onInit()")
                    kept = Path("history.txt").read_text().splitlines()
                    self.assertEqual(kept, lines[:count][-len(kept):])
                    self.assertEqual(len(kept) == count, count == 30000)
                    self.assertGreater(len(kept), 15000)
            finally:
                os.chdir(previous)

    def test_choices_of_the_numbered_models(self):
        """Old settings name models by number. After a new scan those numbers mean nothing."""
        previous = os.getcwd()
        with tempfile.TemporaryDirectory() as folder:
            os.chdir(folder)
            try:
                bodies = "G\tthe game's own\tmnb\\genitals\\0a.mesh\t476\t1x1x1\nG\tMod\tmnb\\genitals\\0b.mesh\t900\t1x1x1\n"
                Path("bodies.txt").write_text(bodies)
                for saved, expected in (("erect=mnb\\genitals\\g7.mesh\n", ["mark 0 flaccid"]),
                                        ("erect=mnb\\genitals\\g7.mesh\nerect=mnb\\genitals\\0b.mesh\n", ["mark 1 erect"]),
                                        ("", [])):
                    Path("settings.txt").write_text("genitalsset=1\n" + saved)
                    lua = LuaRuntime()
                    lua.execute(STUBS)
                    lua.execute((MOD / "init.lua").read_text(encoding="utf-8"))
                    lua.execute("events.onInit() events.onUpdate(0)")
                    self.assertEqual([x for x in lua.eval("sentGenitals").values() if x.startswith("mark")], expected)
            finally:
                os.chdir(previous)


if __name__ == "__main__":
    unittest.main()
