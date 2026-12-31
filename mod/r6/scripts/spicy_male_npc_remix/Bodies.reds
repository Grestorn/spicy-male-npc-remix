module SpicyMaleNpcRemix

// One mesh of a new body: the body itself, or an arm.
public class NewMesh {
  public let m_path: ResRef;
  // For each part: the NPC part it mostly consists of (0 to 10), and a bit for each NPC part it replaces.
  // Parts 0 to 7 are torso, legs and feet, 8 to 10 upper arms, forearms and hands.
  public let m_main: array<Int32>;
  public let m_cover: array<Uint64>;

  // redscript has no shift operator.
  private static func Bit(index: Int32) -> Uint64 {
    let bit: Uint64 = 1ul;
    while index > 0 {
      bit *= 2ul;
      index -= 1;
    }
    return bit;
  }

  public func Shows(index: Int32, visible: Uint64) -> Bool { return (visible & NewMesh.Bit(this.m_main[index])) != 0ul; }

  public func Mask(visible: Uint64) -> Uint64 {
    let mask: Uint64 = 0ul;
    let i: Int32 = 0;
    while i < ArraySize(this.m_main) {
      if this.Shows(i, visible) { mask = mask | NewMesh.Bit(i); }
      i += 1;
    }
    return mask;
  }
}

// An entry of the menu: a new body, or a skin on the game's own bodies. The latter has no meshes, only m_from and m_to.
public class NewBody {
  public let m_name: String;
  public let m_meshes: array<ref<NewMesh>>;
  // The game's bodies, and copies of them with another skin.
  public let m_from: array<ResRef>;
  public let m_to: array<ResRef>;
  public let m_forAverage: Bool;
  public let m_forBig: Bool;
  // Chosen in the menu.
  public let m_average: Bool;
  public let m_big: Bool;
  // Part of a saved outfit, so it is needed without being chosen.
  public let m_isKept: Bool;
  // Always with pubic hair, for bodies with a hairy chest.
  public let m_isHairy: Bool;
  // Men who got it since the last load.
  public let m_averageCount: Int32;
  public let m_bigCount: Int32;
  // Kept so the meshes stay in memory. Only for chosen entries.
  public let m_tokens: array<ref<ResourceToken>>;
  public let m_skins: array<CName>;

  public func IsSkin() -> Bool { return ArraySize(this.m_meshes) == 0; }

  public func Choose(isBig: Bool, on: Bool) -> Void {
    if isBig { this.m_big = on && this.m_forBig; } else { this.m_average = on && this.m_forAverage; }
    this.LoadOrFree();
  }

  public func Keep(on: Bool) -> Void {
    this.m_isKept = on;
    this.LoadOrFree();
  }

  private func LoadOrFree() -> Void {
    if !this.m_average && !this.m_big && !this.m_isKept {
      ArrayClear(this.m_tokens);
      ArrayClear(this.m_skins);
      return;
    }
    if ArraySize(this.m_tokens) > 0 { return; }
    for mesh in this.m_meshes { this.Load(mesh.m_path); }
    for path in this.m_to { this.Load(path); }
  }

  private func Load(path: ResRef) -> Void {
    ArrayPush(this.m_tokens, GameInstance.GetResourceDepot().LoadResource(path));
  }

  public func IsLoaded() -> Bool {
    for token in this.m_tokens { if !token.IsLoaded() { return false; } }
    return ArraySize(this.m_tokens) > 0;
  }

  // The game's body in this entry's skin, or the path itself.
  public func Reskinned(path: ResRef) -> ResRef {
    let i: Int32 = 0;
    while i < ArraySize(this.m_from) {
      if Equals(this.m_from[i], path) { return this.m_to[i]; }
      i += 1;
    }
    return path;
  }

  // The NPC parts of those visible that the new meshes do not supply. One is only supplied if all pieces of it are shown.
  public func Kept(visible: Uint64) -> Uint64 {
    let supplied: Uint64 = 0ul;
    let incomplete: Uint64 = 0ul;
    for mesh in this.m_meshes {
      let i: Int32 = 0;
      while i < ArraySize(mesh.m_main) {
        if mesh.Shows(i, visible) { supplied = supplied | mesh.m_cover[i]; } else { incomplete = incomplete | mesh.m_cover[i]; }
        i += 1;
      }
    }
    let complete: Uint64 = supplied - (supplied & incomplete);
    return visible - (visible & complete);
  }

  // The skins that the body and its arms have in common, empty while they are still loading.
  public func Skins() -> array<CName> {
    if ArraySize(this.m_skins) > 0 { return this.m_skins; }
    let common: array<CName>;
    let i: Int32 = 0;
    while i < ArraySize(this.m_meshes) && i < ArraySize(this.m_tokens) {
      if !this.m_tokens[i].IsLoaded() { return this.m_skins; }
      let mesh: ref<CMesh> = this.m_tokens[i].GetResource() as CMesh;
      if !IsDefined(mesh) { return this.m_skins; }
      let names: array<CName>;
      ArrayClear(names);
      for appearance in mesh.appearances {
        if i == 0 || ArrayContains(common, appearance.name) { ArrayPush(names, appearance.name); }
      }
      common = names;
      i += 1;
    }
    this.m_skins = common;
    return this.m_skins;
  }
}

// A man who gets another look and then his own again, so that the game builds him with the current settings.
public class WatchedMan {
  // The number the menu gave him.
  public let m_ticket: Int32;
  public let m_puppet: wref<NPCPuppet>;
  public let m_id: Uint64;
  public let m_look: CName;
  public let m_template: ResRef;
  public let m_isBig: Bool;
  // How often the game gave him a look since then, and whether his own was built with the settings.
  public let m_rebuilds: Int32;
  public let m_isApplied: Bool;
}

// Trousers or shorts of V in one colour. The menu holds the list.
public class Garment {
  public let m_category: Int32;
  public let m_path: ResRef;
  public let m_colour: CName;
  // The parts of the mesh to show.
  public let m_mask: Uint64;
  // The parts of the body that are completely inside, as bits.
  public let m_hides: Int32;
  public let m_isBig: Bool;
  // The fly is open: through the opening his penis can be seen.
  public let m_open: Bool;
}

// Pants of a mod can come in versions for other bodies. For men with this body, m_fitted replaces m_path.
public class GarmentFit {
  public let m_path: ResRef;
  public let m_body: ResRef;
  public let m_fitted: ResRef;
}

// What a man got: remembered for everyone who was built, and saved by the user for some looks.
public class Outfit {
  // The man, only for those who were built.
  public let m_id: Uint64;
  public let m_look: CName;
  // As in ClothingFor.
  public let m_clothing: Int32;
  // The entry of the list, empty for the game's own body.
  public let m_body: String;
  // Null if he wears none from the list, or if the file is gone.
  public let m_garment: ref<Garment>;
  // The model's file and part, empty for none.
  public let m_model: String;
  public let m_part: Int32;
  // The shape of his pubic hair, empty for none.
  public let m_shape: String;
  public let m_isBarefoot: Bool;
  // When the game began to show him as the simple figure, and whether his real look was shown before. For the report.
  public let m_proxySince: Float;
  public let m_wasShown: Bool;
}

// One of the genitals meshes that the scan copied into our archive, with the mark from the menu.
// A model serves one shape only: 0 not used, 1 erect, 2 flaccid.
public class GenitalSource {
  public let m_path: ResRef;
  // The name of our copy, also for a model that comes from the mod itself. The patches of pubic hair are named after it.
  public let m_file: String;
  public let m_vertices: Int32;
  public let m_kind: Int32;
  // The part of the mesh to show, as a bit. Some hold several variants in the same place. 0 shows everything.
  public let m_part: Int32;
  // The only skin tone the model has, or empty if it has all or it is not known.
  public let m_tone: CName;
  // Its skins for the six plain tones, in their order. Empty if they have the usual names.
  public let m_skins: array<CName>;
  // Kept so the mesh stays in memory once it is chosen.
  public let m_token: ref<ResourceToken>;
  // For the jiggle test: a copy of the same model that keeps the joints the game uses for V's penis. Empty when
  // the model has none of them.
  public let m_dangle: String;
  public let m_dangleToken: ref<ResourceToken>;
  // Copies the scan fitted to the two big bodies of the game: first the ordinary one, then the boxer body.
  // Empty when this model does not fit there; then big men never use it.
  public let m_big: array<String>;
  public let m_bigDangle: array<String>;
  // Kept so those meshes stay in memory once a man needs one.
  public let m_bigTokens: array<ref<ResourceToken>>;
  public let m_bigDangleTokens: array<ref<ResourceToken>>;

  // Is this mesh the model, with or without jiggle, for any of the bodies it was fitted to?
  public func IsMesh(path: ResRef) -> Bool {
    if Equals(this.m_path, path) { return true; }
    if NotEquals(this.m_dangle, "") && Equals(ResRef.FromString(this.m_dangle), path) { return true; }
    for body in this.m_big { if NotEquals(body, "") && Equals(ResRef.FromString(body), path) { return true; } }
    for body in this.m_bigDangle { if NotEquals(body, "") && Equals(ResRef.FromString(body), path) { return true; } }
    return false;
  }
}

// The pubic hair that the scan fitted to one body: a file for each penis model, and one for none.
public class PubicFit {
  public let m_body: ResRef;
  public let m_start: String;
}
