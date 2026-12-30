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
clothing, press, hotkeys, excludedLooks = 0, nil, {}, {}
range, slide, labels = 0, nil, {}
sentGenitals, genitalModeSent = {}, nil
sentPubic, penisFiles = {}, {}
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
           SetClothing = function(_, new) clothing = new end, Clothing = function() return clothing end,
           ClearGenitals = function() sentGenitals = {} end,
           ClearPubicHair = function() sentPubic = {} end,
           AddPubicFit = function(_, body, start) sentPubic[#sentPubic + 1] = 'fit ' .. body .. ' ' .. start end,
           AddPubicShape = function(_, shape) sentPubic[#sentPubic + 1] = 'shape ' .. shape end,
           SetHairy = function(_, index, on) if on then sentPubic[#sentPubic + 1] = 'hairy ' .. index end end,
           SetPubicMode = function(_, mode) sentPubic[#sentPubic + 1] = 'mode ' .. mode end,
           AddGenital = function(_, path, vertices, part, tone, file) penisFiles[#penisFiles + 1] = file; sentGenitals[#sentGenitals + 1] = path .. ' ' .. vertices .. (part > 0 and ' part ' .. part or '') .. tone end,
           MarkGenital = function(_, index, kind) sentGenitals[#sentGenitals + 1] = 'mark ' .. index .. ' ' .. kind end,
           SetGenitalMode = function(_, mode) genitalModeSent = mode end,
           Describe = function() return "some man" end,
           Info = function() return { 'look_1', 'Character.Man', entry, kind, '03_ca_senna', original, reason, genitalIndex or '-1', pubicLook or '' } end,
           Range = function() return range end, SetRange = function(_, new) range = new end,
           SetExcluded = function(_, look, on) excludedLooks[look.value] = on end,
           WatchRebuild = function(_, who, ticket) if who.reason then return who.reason end
             for _, other in pairs(watched) do if other == who or other.own == who.own then return 'busy' end end
             watched[ticket], who.rebuilds, who.applied = who, 0, false return '' end,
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
  SetNextWindowPos = number, SetNextWindowSize = number, SetNextWindowSizeConstraints = number, SetWindowFontScale = number, SetNextItemWidth = number,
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
  SliderInt = function(_, value) return slide or value, slide ~= nil end, Button = function(label) return clicked(press, label) end, SmallButton = function(label) return clicked(press, label) end,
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
                lua.execute(script)
                lua.execute("events.onInit() events.onUpdate(0) events.onOverlayOpen() events.onDraw()")
                self.assertEqual(list(lua.eval("sentBodies").values()), [
                    "body Adonis", "mesh a.mesh", "part 0 3", "part 7 192", "mesh arm.mesh", "part 8 256",
                    "body RIPPED", "reskin x.mesh y.mesh false", "reskin big.mesh z.mesh true"])
                # Every G line is passed on as a possible source, with the default mode "Mixed". A fresh
                # install has nothing ticked, so the meshes the game ships are on by default — flaccid,
                # because the game never shows them erect, and they have no erect box at all.
                self.assertEqual(list(lua.eval("sentGenitals").values()),
                                 ["mnb\\genitals\\g1.mesh 1098", "mark 0 flaccid", "mnb\\genitals\\g2.mesh 6939"])
                self.assertEqual(lua.eval("genitalModeSent"), 1)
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
                lua.execute("click = 'Topless' events.onDraw() click = nil hotkeys.show_info() hotkeys.show_info()")
                self.assertEqual(lua.eval("clothing"), 1)
                history = Path("history.txt").read_text().splitlines()
                self.assertEqual([line.split("selected: ")[1] for line in history],
                                 ["clothes: Topless",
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
                for typed, expected in ((30, 30), (999, 50), (19, 0), (-5, 0)):
                    lua.execute(f"slide = {typed} events.onDraw() slide = nil")
                    self.assertEqual(lua.eval("range"), expected)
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
                lua.execute("excludedLooks, chosen, clothing, range = {}, {}, 0, 0")
                lua.execute((MOD / "init.lua").read_text(encoding="utf-8"))
                lua.execute("events.onInit() events.onUpdate(0)")
                self.assertTrue(lua.eval("excludedLooks.look_1"))
                self.assertTrue(lua.eval("chosen['average 0'] and chosen['big 1'] and not chosen['average 1']"))
                self.assertEqual((lua.eval("clothing"), lua.eval("range")), (1, 30))
                # The naked mode is passed to the script as 3.
                lua.execute("events.onOverlayOpen() click = 'Naked##clothes' events.onDraw() click = nil")
                self.assertEqual(lua.eval("clothing"), 3)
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

    def test_applying_to_men_who_are_already_there(self):
        previous = os.getcwd()
        with tempfile.TemporaryDirectory() as folder:
            os.chdir(folder)
            try:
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

    def test_variants_and_recommended_choices(self):
        previous = os.getcwd()
        with tempfile.TemporaryDirectory() as folder:
            os.chdir(folder)
            try:
                bag = "mnb\\genitals\\bf13edcb7d1ecc09.mesh"
                lines = ["G\tBag 1\t" + bag + "\t6936\t7x23x15\t0\t\t1", "G\tBag 2\t" + bag + "\t6936\t7x23x15\t0\t\t2\tdp77\\own.mesh",
                         "G\tUnknown\tmnb\\genitals\\0c.mesh\t900\t1x1x1\t0\t\t0",
                         "G\tSenna\tmnb\\genitals\\c8657b9a7426cfa9.mesh\t940\t1x1x1\t1\t03_ca_senna\t0"]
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
                self.assertIn("mnb\\genitals\\c8657b9a7426cfa9.mesh 94003_ca_senna", sent)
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
                self.assertEqual(sent(), fits + ["shape bush", "mode 1"])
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
                self.assertTrue(outdated("press = 'Undress men completely' events.onDraw()"))
                self.assertEqual(lua.eval("clothing"), 3)
                self.assertFalse(outdated("press = 'Apply to men nearby' events.onDraw()"))
                self.assertTrue(outdated("click = 'Mixed##penis' events.onDraw()"))
                # After loading everyone is built anew.
                self.assertFalse(outdated("keep, Game.GetPlayer = Game.GetPlayer, function() end events.onUpdate(0) Game.GetPlayer = keep"))
                self.assertTrue(outdated("tick = 'Own skin##average0' events.onDraw()"))
                # In the main menu there is a player, but nobody nearby.
                self.assertFalse(outdated("isMainMenu = true tick = 'Own skin##average0' events.onDraw()"))
                self.assertIn("The settings apply when you load a saved game.", list(lua.eval("texts").values()))
                # The game's answer can be wrong, so the button still works.
                searches = lambda: Path("history.txt").read_text().count("search: note")
                before = searches()
                lua.execute("press = 'Apply to men nearby' events.onDraw() events.onUpdate(0) isMainMenu = nil")
                self.assertFalse(outdated())
                self.assertEqual(searches(), before + 1)
                self.assertTrue(outdated("tick = 'Own skin##average0' events.onDraw()"))
                # Each tab works alone and with everything folded.
                lua.execute("""closed = setmetatable({}, { __index = function() return true end })
                    for _, name in ipairs({ 'Average men', 'Big men', 'Clothes', 'Naked men', 'Characters', 'Scan' }) do tab = name events.onDraw() end""")
                # While men are being changed, it shows how many are left.
                lua.execute("nearby = { newMan(1, 'x') } hotkeys.apply_all()")
                self.assertFalse(outdated())
                self.assertIn("1 left", list(lua.eval("texts").values()))
            finally:
                os.chdir(previous)

    def test_all_or_none_of_a_body_and_the_warning_about_clothes(self):
        previous = os.getcwd()
        with tempfile.TemporaryDirectory() as folder:
            os.chdir(folder)
            try:
                Path("bodies.txt").write_text("B\tAdonis\nP\ta.mesh\nB\tAdonis + Skin\nP\tb.mesh\nB\tAtlas\nP\tc.mesh\n"
                                              "S\tSkin\nR\tx.mesh\ty.mesh\t0\nR\tbig.mesh\tz.mesh\t1\nS\tOther\nR\tx.mesh\tw.mesh\t0\nR\tbig.mesh\tv.mesh\t1\n")
                lua = LuaRuntime()
                lua.execute(STUBS)
                lua.execute((MOD / "init.lua").read_text(encoding="utf-8"))
                lua.execute("events.onInit() events.onUpdate(0) events.onOverlayOpen()")
                on = lambda: sorted(name for name, value in lua.eval("chosen").items() if value)
                def press(label):
                    lua.execute("sentPubic = {} press = ... events.onDraw() press = nil texts = {} events.onDraw()", label)
                    return [text for text in lua.eval("texts").values() if text.startswith("Clothes are made")]
                # Skins on the game's own body keep its shape, so clothes fit.
                self.assertFalse(press("All##averageThe game's body"))
                self.assertEqual(on(), ["average 3", "average 4", "big -1"])
                # The files are loaded once, not for every entry.
                self.assertEqual([x for x in lua.eval("sentPubic").values()].count("mode 1"), 1)
                self.assertTrue(press("All##averageAdonis"))
                self.assertEqual(on(), ["average 0", "average 1", "average 3", "average 4", "big -1"])
                press("All##bigThe game's body")
                press("None##averageThe game's body")
                self.assertEqual(on(), ["average 0", "average 1", "big 3", "big 4"])
                self.assertFalse(press('Switch to "Topless"'))
                self.assertEqual(lua.eval("clothing"), 1)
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

    def test_the_last_scan(self):
        previous = os.getcwd()
        with tempfile.TemporaryDirectory() as folder:
            os.chdir(folder)
            try:
                def start():
                    lua = LuaRuntime()
                    lua.execute(STUBS)
                    lua.execute("ImGui.SetClipboardText = function(text) copied = text end")
                    lua.execute((MOD / "init.lua").read_text(encoding="utf-8"))
                    lua.execute("events.onInit() events.onUpdate(0) events.onOverlayOpen() tab = 'Scan' events.onDraw()")
                    return lua, list(lua.eval("texts").values())
                lua, texts = start()
                self.assertIn("There was none yet, or it found nothing.", texts)
                self.assertIn('3. Start "Scan Mods.bat". It suggests the staging folder of Vortex or Mod Organizer 2.', texts)
                Path("bodies.txt").write_text(BODIES)
                Path("body_finder").mkdir()
                # As older versions wrote it, and then with everything.
                Path("body_finder/last search.txt").write_text("  Body: Adonis\n")
                lua, texts = start()
                self.assertIn("Bodies and skins: 2, penis models: 2", texts)
                Path("body_finder/last search.txt").write_bytes(
                    b"Date: 2026-12-29 20:00\r\nProgram: G:\\game\\mod\r\nFolder: G:\\mods\r\n  No mod for the game in a.zip.\r\n  b.7z could not be unpacked completely. If it is a body mod, extract it.\r\n  Body: Adonis\r\n"
                    b"  Skipped Atlas: it needs another mod that was not found, 2 files are missing, such as\r\n      base\\x.mesh\r\nGenitals: Bag\r\n")
                lua, texts = start()
                for text in ("2026-12-29 20:00", "G:\\mods", "No mod for the game in a.zip.", "b.7z could not be unpacked completely. If it is a body mod, extract it.",
                             "Skipped Atlas: it needs another mod that was not found, 2 files are missing, such as base\\x.mesh"):
                    self.assertIn(text, texts)
                self.assertIn("Left out  (3)###leftout", list(lua.eval("headers").values()))
                lua.execute("press = 'Copy the path' events.onDraw()")
                self.assertEqual(lua.eval("copied"), "G:\\game\\mod")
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
