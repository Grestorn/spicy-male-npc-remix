module SpicyMaleNpcRemix

// What the CET window talks to. Locked: see m_lock. The functions without it take the lock themselves where they need it, or only
// read what nothing but the menu changes, and numbers.
public class BodyTweaksBridge extends ScriptableSystem {
  private func OnAttach() -> Void { BodyTweaksService.Get().Start(); }

  public func ClearBodies() -> Void { let service: ref<BodyTweaksService> = BodyTweaksService.Locked(); service.ClearBodies(); service.Unlock(); }
  public func AddBody(name: String) -> Void { let service: ref<BodyTweaksService> = BodyTweaksService.Locked(); service.AddBody(name); service.Unlock(); }
  public func AddMesh(path: String) -> Void { let service: ref<BodyTweaksService> = BodyTweaksService.Locked(); service.AddMesh(path); service.Unlock(); }
  public func AddMeshPart(main: Int32, cover: Int32) -> Void { let service: ref<BodyTweaksService> = BodyTweaksService.Locked(); service.AddMeshPart(main, cover); service.Unlock(); }
  public func AddReskin(from: String, to: String, isBig: Bool) -> Void { let service: ref<BodyTweaksService> = BodyTweaksService.Locked(); service.AddReskin(from, to, isBig); service.Unlock(); }
  public func Choose(index: Int32, isBig: Bool, on: Bool) -> Void { let service: ref<BodyTweaksService> = BodyTweaksService.Locked(); service.Choose(index, isBig, on); service.Unlock(); }
  public func Count(index: Int32, isBig: Bool) -> Int32 { return BodyTweaksService.Get().Count(index, isBig); }
  public func SetShares(topless: Int32, sexy: Int32, naked: Int32) -> Void { let service: ref<BodyTweaksService> = BodyTweaksService.Locked(); service.SetShares(topless, sexy, naked); service.Unlock(); }
  public func ClearGarments() -> Void { let service: ref<BodyTweaksService> = BodyTweaksService.Locked(); service.ClearGarments(); service.Unlock(); }
  public func AddGarment(category: Int32, path: String, colour: String, mask: Int32, hides: Int32, isBig: Bool, open: Bool) -> Void { let service: ref<BodyTweaksService> = BodyTweaksService.Locked(); service.AddGarment(category, path, colour, mask, hides, isBig, open); service.Unlock(); }
  public func AddGarmentFit(path: String, body: String, fitted: String) -> Void { let service: ref<BodyTweaksService> = BodyTweaksService.Locked(); service.AddGarmentFit(path, body, fitted); service.Unlock(); }
  public func ClearOutfits() -> Void { let service: ref<BodyTweaksService> = BodyTweaksService.Locked(); service.ClearOutfits(); service.Unlock(); }
  public func KeepOutfit(look: CName, clothing: Int32, body: String, model: String, part: Int32, shape: String, isBarefoot: Bool) -> Void { let service: ref<BodyTweaksService> = BodyTweaksService.Locked(); service.KeepOutfit(look, clothing, body, model, part, shape, isBarefoot); service.Unlock(); }
  public func KeepGarment(path: String, colour: String, mask: Int32, hides: Int32, isBig: Bool, open: Bool) -> Void { let service: ref<BodyTweaksService> = BodyTweaksService.Locked(); service.KeepGarment(path, colour, mask, hides, isBig, open); service.Unlock(); }
  public func OutfitOf(target: ref<GameObject>, look: CName) -> array<String> { let service: ref<BodyTweaksService> = BodyTweaksService.Locked(); let result: array<String> = service.OutfitOf(target, look); service.Unlock(); return result; }
  public func SetBarefoot(on: Bool) -> Void { let service: ref<BodyTweaksService> = BodyTweaksService.Locked(); service.SetBarefoot(on); service.Unlock(); }
  public func ClearGenitals() -> Void { let service: ref<BodyTweaksService> = BodyTweaksService.Locked(); service.ClearGenitals(); service.Unlock(); }
  public func AddGenital(path: String, vertices: Int32, part: Int32, tone: String, file: String, dangle: String, big0: String, big1: String, bigDangle0: String, bigDangle1: String) -> Void { let service: ref<BodyTweaksService> = BodyTweaksService.Locked(); service.AddGenital(path, vertices, part, tone, file, dangle, big0, big1, bigDangle0, bigDangle1); service.Unlock(); }
  public func AddGenitalSkin(index: Int32, skin: String) -> Void { let service: ref<BodyTweaksService> = BodyTweaksService.Locked(); service.AddGenitalSkin(index, skin); service.Unlock(); }
  public func MarkGenital(index: Int32, kind: String) -> Void { let service: ref<BodyTweaksService> = BodyTweaksService.Locked(); service.MarkGenital(index, kind); service.Unlock(); }
  public func SetJiggle(on: Bool) -> Void { let service: ref<BodyTweaksService> = BodyTweaksService.Locked(); service.SetJiggle(on); service.Unlock(); }
  public func SetGenitalMode(mode: Int32) -> Void { let service: ref<BodyTweaksService> = BodyTweaksService.Locked(); service.SetGenitalMode(mode); service.Unlock(); }
  public func ClearPubicHair() -> Void { let service: ref<BodyTweaksService> = BodyTweaksService.Locked(); service.ClearPubicHair(); service.Unlock(); }
  public func AddPubicFit(body: String, start: String) -> Void { let service: ref<BodyTweaksService> = BodyTweaksService.Locked(); service.AddPubicFit(body, start); service.Unlock(); }
  public func AddPubicShape(shape: String) -> Void { let service: ref<BodyTweaksService> = BodyTweaksService.Locked(); service.AddPubicShape(shape); service.Unlock(); }
  public func SetHairy(index: Int32, on: Bool) -> Void { let service: ref<BodyTweaksService> = BodyTweaksService.Locked(); service.SetHairy(index, on); service.Unlock(); }
  public func SetPubicMode(mode: Int32) -> Void { let service: ref<BodyTweaksService> = BodyTweaksService.Locked(); service.SetPubicMode(mode); service.Unlock(); }
  public func SetRange(range: Int32) -> Void { let service: ref<BodyTweaksService> = BodyTweaksService.Locked(); service.SetRange(range); service.Unlock(); }
  public func RangeInUse() -> Int32 { return BodyTweaksService.Get().RangeInUse(); }
  public func Range() -> Int32 { return BodyTweaksService.Get().Range(); }
  public func SetExcluded(look: CName, excluded: Bool) -> Void { let service: ref<BodyTweaksService> = BodyTweaksService.Locked(); service.SetExcluded(look, excluded); service.Unlock(); }
  public func Describe(target: ref<GameObject>) -> String { return BodyTweaksService.Get().Describe(target); }
  public func Info(target: ref<GameObject>) -> array<String> { return BodyTweaksService.Get().Info(target); }
  public func WatchRebuild(target: ref<GameObject>, ticket: Int32) -> String { return BodyTweaksService.Get().WatchRebuild(target, ticket); }
  public func Reroll(ticket: Int32) -> Void { let service: ref<BodyTweaksService> = BodyTweaksService.Locked(); service.Reroll(ticket); service.Unlock(); }
  public func StopWatching(ticket: Int32) -> Void { let service: ref<BodyTweaksService> = BodyTweaksService.Locked(); service.StopWatching(ticket); service.Unlock(); }
  public func Rebuilds(ticket: Int32) -> Int32 { let service: ref<BodyTweaksService> = BodyTweaksService.Locked(); let result: Int32 = service.Rebuilds(ticket); service.Unlock(); return result; }
  public func IsApplied(ticket: Int32) -> Bool { let service: ref<BodyTweaksService> = BodyTweaksService.Locked(); let result: Bool = service.IsApplied(ticket); service.Unlock(); return result; }
  public func RebuildNote(ticket: Int32) -> String { let service: ref<BodyTweaksService> = BodyTweaksService.Locked(); let result: String = service.RebuildNote(ticket); service.Unlock(); return result; }
  public func MenNearby(player: ref<GameObject>, distance: Float) -> array<ref<GameObject>> { return BodyTweaksService.Get().MenNearby(player, distance); }
  public func SearchNote() -> String { return BodyTweaksService.Get().SearchNote(); }
  public func ChangedSinceLoad() -> Int32 { return BodyTweaksService.Get().ChangedSinceLoad(); }
  public func Report() -> array<String> { let service: ref<BodyTweaksService> = BodyTweaksService.Locked(); let result: array<String> = service.Report(); service.Unlock(); return result; }
}
