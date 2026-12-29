module SpicyMaleNpcRemix

// Men get bodies and skins that were made for V. "Scan Mods" copies them from the user's mods to paths of their own and
// writes bodies.txt, which the CET part passes on. Only the NPC being assembled is changed, in memory.

// Lives as long as the game runs, so the mode survives loading a save.
public class BodyTweaksService extends ScriptableService {
  private let m_bodies: array<ref<NewBody>>;
  // The game's own bodies take part in the random mix as well.
  private let m_keepAverage: Bool;
  private let m_keepBig: Bool;
  private let m_changedCount: Int32;
  // Men who kept the game's body because the mix chose it, since the last load.
  private let m_keptAverageCount: Int32;
  private let m_keptBigCount: Int32;
  // A man can have his body in two pieces, but is counted once.
  private let m_isCounted: Bool;
  private let m_isStarted: Bool;
  // 0 unchanged, 1 topless, 2 only boxer shorts, 3 naked.
  private let m_clothing: Int32;
  private let m_shorts: ref<ResourceToken>;
  private let m_bigShorts: ref<ResourceToken>;
  // The game has male genitals for V, but never uses them on NPCs. "Scan Mods" copies every usable mesh it can find.
  // All meshes found; the user marks each one as erect or as flaccid, or leaves it out. Mode: 0 none, 1 mixed, 2 erect, 3 flaccid.
  private let m_genitals: array<ref<GenitalSource>>;
  private let m_genitalMode: Int32 = 1;
  private let m_genitalsAdded: Int32;
  private let m_genitalsErect: Int32;
  private let m_genitalsFlaccid: Int32;
  // Pubic hair is a mesh of its own, whose skins are named after shape and colour. Mode: 0 none, 1 some men, 2 all men.
  // Men with a body marked as hairy have it in every mode.
  private let m_pubicFits: array<ref<PubicFit>>;
  private let m_pubicShapes: array<String>;
  private let m_pubicMode: Int32;
  private let m_ownIsHairy: Bool;
  private let m_pubicPaths: array<ResRef>;
  private let m_pubicTokens: array<ref<ResourceToken>>;
  private let m_pubicAdded: Int32;
  private let m_shownCount: Int32;
  // Names of looks the user wants left alone.
  private let m_excluded: array<CName>;
  // 0 is the game's own distance. At 40 the switch can no longer be seen.
  private let m_range: Int32 = 40;
  private let m_rangeApplied: Bool;
  private let m_distances: ref<ResourceToken>;
  private let m_garmentData: Int32;
  private let m_garmentDataForBody: Int32;
  // The game's own body, for the skins it has.
  private let m_original: ref<NewBody>;
  private let m_otherBodies: array<ResRef>;
  private let m_bodiesAdded: Int32;
  private let m_reasons: array<String>;
  private let m_reasonCounts: array<Int32>;
  // For the note button: looks and why they were left alone.
  private let m_reasonLooks: array<CName>;
  private let m_lookReasons: array<String>;
  private let m_countBeforeLoad: Int32;
  private let m_notReady: Int32;
  private let m_componentsAdded: Int32;
  private let m_skippedSkins: array<String>;
  private let m_watched: array<ref<WatchedMan>>;
  // Everyone who appeared. The game reports them from several threads, so the list is locked.
  private let m_people: array<wref<NPCPuppet>>;
  private let m_peopleLock: RWLock;
  // Men are built in jobs, several at the same time, while the menu changes the same lists. Held for a whole build and for every
  // call from the menu that changes or reads what a build changes. It cannot be taken twice, so only Locked, OnEntityExtract and
  // functions that the bridge calls directly may take it, and nothing may return in between.
  private let m_lock: RWLock;
  private let m_searchNote: String;

  private static func Average() -> ResRef {
    return r"base\\characters\\common\\base_bodies\\man_average\\t0_000_ma_base__full.mesh";
  }

  private static func Muscular() -> ResRef {
    return r"base\\characters\\common\\base_bodies\\man_average\\t0_002_ma_muscular__full.mesh";
  }

  // The same body with other detail levels, used by crowds and close-ups. Parts are numbered the same way.
  private static func Crowd() -> ResRef {
    return r"base\\characters\\common\\base_bodies\\man_average\\t0_000_ma_base__full_lc.mesh";
  }

  private static func CloseUp() -> ResRef {
    return r"base\\characters\\common\\base_bodies\\man_average\\t0_000_ma_base__full_hql.mesh";
  }

  // Pieces some looks have in place of a body.
  private static func Collar() -> ResRef {
    return r"base\\characters\\common\\base_bodies\\man_average\\t0_000_ma_base__collar_big.mesh";
  }

  private static func Calves() -> ResRef {
    return r"base\\characters\\common\\base_bodies\\man_average\\_old_to_delete\\l0_003_ma_boxer__cs.mesh";
  }

  // Big muscular men. The new bodies do not fit their skeleton, so they undress with this one. Parts are numbered the same way.
  private static func Big() -> ResRef {
    return r"base\\characters\\common\\base_bodies\\man_big\\t0_000_mb_base__full.mesh";
  }

  // The same with a metal elbow as a twelfth part, so the next detail level starts one bit later each time.
  private static func BigBoxer() -> ResRef {
    return r"base\\characters\\common\\base_bodies\\man_big\\t0_003_mb_boxer__full.mesh";
  }

  private static func IsBigBody(part: ref<entSkinnedMeshComponent>) -> Bool {
    let path: ResRef = ResourceAsyncRef.GetPath(part.mesh);
    return Equals(path, BodyTweaksService.Big()) || Equals(path, BodyTweaksService.BigBoxer());
  }

  private static func BigShorts() -> ResRef {
    return r"base\\characters\\garment\\citizen_casual\\legs\\l1_008_shorts__long\\l1_008_mb_shorts__long_boxer.mesh";
  }

  private static func Shorts() -> ResRef {
    return r"base\\characters\\garment\\citizen_casual\\legs\\l1_049_shorts__boxers\\l1_049_ma_shorts__boxers.mesh";
  }

  public static func Get() -> ref<BodyTweaksService> {
    return GameInstance.GetScriptableServiceContainer().GetService(n"SpicyMaleNpcRemix.BodyTweaksService") as BodyTweaksService;
  }

  // For the bridge. Every call needs an Unlock.
  public static func Locked() -> ref<BodyTweaksService> {
    let service: ref<BodyTweaksService> = BodyTweaksService.Get();
    RWLock.Acquire(service.m_lock);
    return service;
  }
  public func Unlock() -> Void { RWLock.Release(this.m_lock); }

  // The list from bodies.txt, one call per line. Every call after AddBody belongs to that body.
  public func ClearBodies() -> Void { ArrayClear(this.m_bodies); }
  public func AddBody(name: String) -> Void {
    let body: ref<NewBody> = new NewBody();
    body.m_name = name;
    ArrayPush(this.m_bodies, body);
  }
  public func AddMesh(path: String) -> Void {
    let body: ref<NewBody> = ArrayLast(this.m_bodies);
    let mesh: ref<NewMesh> = new NewMesh();
    mesh.m_path = ResRef.FromString(path);
    ArrayPush(body.m_meshes, mesh);
    body.m_forAverage = true;
  }
  public func AddMeshPart(main: Int32, cover: Int32) -> Void {
    let body: ref<NewBody> = ArrayLast(this.m_bodies);
    let mesh: ref<NewMesh> = ArrayLast(body.m_meshes);
    ArrayPush(mesh.m_main, Clamp(main, 0, 10));
    ArrayPush(mesh.m_cover, Cast<Uint64>(cover) & 2047ul);
  }
  public func AddReskin(from: String, to: String, isBig: Bool) -> Void {
    let body: ref<NewBody> = ArrayLast(this.m_bodies);
    ArrayPush(body.m_from, ResRef.FromString(from));
    ArrayPush(body.m_to, ResRef.FromString(to));
    if isBig { body.m_forBig = true; } else { body.m_forAverage = true; }
  }

  // Index -1 is the game's own body.
  public func Choose(index: Int32, isBig: Bool, on: Bool) -> Void {
    if index < 0 {
      if isBig { this.m_keepBig = on; } else { this.m_keepAverage = on; }
    } else {
      if index < ArraySize(this.m_bodies) { this.m_bodies[index].Choose(isBig, on); }
    }
    this.ForgetReasons();
  }

  private func HasChoice(isBig: Bool) -> Bool {
    for body in this.m_bodies { if (isBig ? body.m_big : body.m_average) { return true; } }
    return false;
  }

  private func ForgetReasons() -> Void {
    ArrayClear(this.m_reasonLooks);
    ArrayClear(this.m_lookReasons);
  }
  // Men who got an entry since the last load. -1 is the game's own body.
  public func Count(index: Int32, isBig: Bool) -> Int32 {
    if index < 0 { return isBig ? this.m_keptBigCount : this.m_keptAverageCount; }
    if index >= ArraySize(this.m_bodies) { return 0; }
    return isBig ? this.m_bodies[index].m_bigCount : this.m_bodies[index].m_averageCount;
  }

  private func CountMan(body: ref<NewBody>, isBig: Bool) -> Void {
    if this.m_isCounted { return; }
    this.m_isCounted = true;
    if !IsDefined(body) {
      if isBig { this.m_keptBigCount += 1; } else { this.m_keptAverageCount += 1; }
      return;
    }
    if isBig { body.m_bigCount += 1; } else { body.m_averageCount += 1; }
    this.m_changedCount += 1;
  }

  public func SetClothing(clothing: Int32) -> Void {
    this.m_clothing = Clamp(clothing, 0, 3);
    this.ForgetReasons();
  }
  public func Clothing() -> Int32 { return this.m_clothing; }
  // The body finder copied the genitals meshes into our archive and named them here, one call per mesh.
  public func ClearGenitals() -> Void { ArrayClear(this.m_genitals); }
  public func AddGenital(path: String, vertices: Int32, part: Int32, tone: String, file: String) -> Void {
    let source: ref<GenitalSource> = new GenitalSource();
    source.m_path = ResRef.FromString(path);
    source.m_file = file;
    source.m_vertices = vertices;
    source.m_part = part;
    source.m_tone = StringToName(tone);
    ArrayPush(this.m_genitals, source);
  }
  // The user marks in the menu, for each mesh, whether it is erect or flaccid. A mesh marked for
  // neither is not used at all. Anything the game ships itself is only ever flaccid.
  public func MarkGenital(index: Int32, kind: String) -> Void {
    if index < 0 || index >= ArraySize(this.m_genitals) { return; }
    let source: ref<GenitalSource> = this.m_genitals[index];
    if Equals(kind, "erect") { source.m_kind = 1; }
    else if Equals(kind, "flaccid") { source.m_kind = 2; }
    else { source.m_kind = 0; }
    if source.m_kind > 0 && !IsDefined(source.m_token) { source.m_token = GameInstance.GetResourceDepot().LoadResource(source.m_path); }
  }
  // 0 none, 1 mix, 2 erect only, 3 flaccid only.
  // Called after the marks. If there are none, the fallback has to be loaded before the first man needs it.
  public func SetGenitalMode(mode: Int32) -> Void {
    this.m_genitalMode = Clamp(mode, 0, 3);
    if this.m_genitalMode == 0 { return; }
    for source in this.m_genitals { if source.m_kind > 0 { return; } }
    let best: ref<GenitalSource> = this.MostDetailed();
    if IsDefined(best) && !IsDefined(best.m_token) { best.m_token = GameInstance.GetResourceDepot().LoadResource(best.m_path); }
  }

  private func MostDetailed() -> ref<GenitalSource> {
    let best: ref<GenitalSource>;
    for source in this.m_genitals {
      if !IsDefined(best) || source.m_vertices > best.m_vertices { best = source; }
    }
    return best;
  }
  // The menu sends everything about pubic hair again after each change that matters for it, SetPubicMode last.
  public func ClearPubicHair() -> Void {
    ArrayClear(this.m_pubicFits);
    ArrayClear(this.m_pubicShapes);
    this.m_ownIsHairy = false;
    for body in this.m_bodies { body.m_isHairy = false; }
  }
  public func AddPubicFit(body: String, start: String) -> Void {
    let fit: ref<PubicFit> = new PubicFit();
    fit.m_body = ResRef.FromString(body);
    fit.m_start = start;
    ArrayPush(this.m_pubicFits, fit);
  }
  public func AddPubicShape(shape: String) -> Void { ArrayPush(this.m_pubicShapes, shape); }
  // Index -1 is the game's own body.
  public func SetHairy(index: Int32, on: Bool) -> Void {
    if index < 0 { this.m_ownIsHairy = on; }
    else if index < ArraySize(this.m_bodies) { this.m_bodies[index].m_isHairy = on; }
  }
  // Loads what the current choices can need, so that the first man has it as well. The files are tiny.
  public func SetPubicMode(mode: Int32) -> Void {
    this.m_pubicMode = Clamp(mode, 0, 2);
    ArrayClear(this.m_pubicPaths);
    ArrayClear(this.m_pubicTokens);
    let penises: array<String> = ["none.mesh"];
    if this.m_genitalMode > 0 {
      for source in this.m_genitals {
        if source.m_kind > 0 && !ArrayContains(penises, source.m_file) { ArrayPush(penises, source.m_file); }
      }
      if ArraySize(penises) == 1 && IsDefined(this.MostDetailed()) { ArrayPush(penises, this.MostDetailed().m_file); }
    }
    for fit in this.m_pubicFits {
      if this.NeedsPubicHair(fit.m_body) {
        for penis in penises { this.PubicToken(ResRef.FromString(fit.m_start + penis)); }
      }
    }
  }

  // Can a man with this body mesh have pubic hair? The game's bodies always count: men with special skins keep them.
  private func NeedsPubicHair(path: ResRef) -> Bool {
    for body in this.m_bodies {
      if !body.IsSkin() && Equals(body.m_meshes[0].m_path, path) { return body.m_average && (this.m_pubicMode > 0 || body.m_isHairy); }
    }
    if this.m_pubicMode > 0 || this.m_ownIsHairy { return true; }
    for body in this.m_bodies { if body.IsSkin() && body.m_average && body.m_isHairy { return true; } }
    return false;
  }

  private func PubicToken(path: ResRef) -> ref<ResourceToken> {
    let index: Int32 = ArrayFindFirst(this.m_pubicPaths, path);
    if index >= 0 { return this.m_pubicTokens[index]; }
    let token: ref<ResourceToken> = GameInstance.GetResourceDepot().LoadResource(path);
    ArrayPush(this.m_pubicPaths, path);
    ArrayPush(this.m_pubicTokens, token);
    return token;
  }

  public func SetRange(range: Int32) -> Void {
    this.m_range = range <= 0 ? 0 : Clamp(range, 20, 50);
    this.m_rangeApplied = false;
    this.ApplyRange();
  }

  // The game reads the table while it runs. It may still be loading when the first men appear.
  private func ApplyRange() -> Void {
    let table: ref<entDistanceLODsPresets> = this.Distances();
    if this.m_rangeApplied || this.m_range == 0 || !IsDefined(table) { return; }
    // Only the last two steps grow, so the finest models are not used for longer than before.
    let i: Int32 = 0;
    while i < 4 {
      table.definitions[i].cinematicDistanceLODs[2] = MaxF(15.0, Cast<Float>(this.m_range) * 0.4);
      table.definitions[i].cinematicDistanceLODs[3] = Cast<Float>(this.m_range);
      i += 1;
    }
    this.m_rangeApplied = true;
  }

  // The game's table of view distances. Characters are only updated properly with the cinematic set, not with those of vehicles.
  private func Distances() -> ref<entDistanceLODsPresets> {
    if !IsDefined(this.m_distances) || !this.m_distances.IsLoaded() { return null; }
    let json: ref<JsonResource> = this.m_distances.GetResource() as JsonResource;
    if !IsDefined(json) { return null; }
    let inner: ref<JsonResource> = json.root as JsonResource;
    return (IsDefined(inner) ? inner.root : json.root) as entDistanceLODsPresets;
  }

  public func Range() -> Int32 { return this.m_range; }
  public func SetExcluded(look: CName, excluded: Bool) -> Void {
    ArrayRemove(this.m_excluded, look);
    this.ForgetReasons();
    if excluded { ArrayPush(this.m_excluded, look); }
  }
  public func ChangedSinceLoad() -> Int32 { return this.m_changedCount - this.m_countBeforeLoad; }

  // Called by the bridge at the start of every session. The part below the check runs only once.
  public func Start() -> Void {
    RWLock.Acquire(this.m_lock);
    this.m_countBeforeLoad = this.m_changedCount;
    ArrayClear(this.m_watched);
    this.m_keptAverageCount = 0;
    this.m_keptBigCount = 0;
    for body in this.m_bodies {
      body.m_averageCount = 0;
      body.m_bigCount = 0;
    }
    RWLock.Release(this.m_lock);
    // Nothing is built through this script before the callbacks below exist.
    if this.m_isStarted { return; }
    this.m_isStarted = true;
    this.m_shorts = GameInstance.GetResourceDepot().LoadResource(BodyTweaksService.Shorts());
    this.m_bigShorts = GameInstance.GetResourceDepot().LoadResource(BodyTweaksService.BigShorts());
    this.m_distances = GameInstance.GetResourceDepot().LoadResource(r"engine\\systems\\visual_controller_lod_distances.json");
    this.m_original = new NewBody();
    let average: ref<NewMesh> = new NewMesh();
    average.m_path = BodyTweaksService.Average();
    ArrayPush(this.m_original.m_meshes, average);
    this.m_original.m_forAverage = true;
    this.m_original.Choose(false, true);
    this.m_otherBodies = BodyTweaksService.OtherBodies();
    GameInstance.GetCallbackSystem().RegisterCallback(n"Entity/Extract", this, n"OnEntityExtract")
      .SetLifetime(CallbackLifetime.Forever);
    GameInstance.GetCallbackSystem().RegisterCallback(n"Entity/Reassemble", this, n"OnEntityReassemble")
      .SetLifetime(CallbackLifetime.Forever);
    let attached: ref<CallbackSystemHandler> = GameInstance.GetCallbackSystem().RegisterCallback(n"Entity/AfterAttach", this, n"OnEntityAttached");
    attached.AddTarget(EntityTarget.Type(n"NPCPuppet"));
    attached.SetLifetime(CallbackLifetime.Forever);
  }

  private cb func OnEntityExtract(event: ref<EntityBuilderEvent>) {
    let builder: ref<EntityBuilderWrapper> = event.GetEntityBuilder();
    if !IsDefined(builder) { return; }
    RWLock.Acquire(this.m_lock);
    this.ChangeMan(builder);
    RWLock.Release(this.m_lock);
  }

  // Only while locked.
  private func ChangeMan(builder: ref<EntityBuilderWrapper>) -> Void {
    let template: ref<EntityBuilderTemplateWrapper> = builder.GetTemplate();
    let watched: ref<WatchedMan> = this.WatchedFor(builder, template);
    let isRebuild: Bool = IsDefined(watched);
    if isRebuild { watched.m_isApplied = true; }
    if this.m_clothing == 0 && !this.HasChoice(false) && !this.HasChoice(true) { return; }
    if !IsDefined(template) || (!isRebuild && !IsDefined(template.GetEntity() as NPCPuppet)) { return; }
    if BodyTweaksService.IsYoung(TDBID.ToStringDEBUG(builder.GetRecordID()))
      || BodyTweaksService.IsYoung(NameToString(builder.GetAppearanceName())) {
      this.CountReason("name of a teenager, youngster or child", builder.GetAppearanceName());
      return;
    }

    if ArrayContains(this.m_excluded, builder.GetAppearanceName()) {
      this.CountReason("excluded by you", builder.GetAppearanceName());
      return;
    }

    // The same man keeps his body as long as he exists.
    let id: Uint64 = isRebuild ? watched.m_id : BodyTweaksService.HashOf(builder.GetEntityID());
    let seed: Uint64 = id + NameToHash(builder.GetAppearanceName());
    // Read before ShowBody adds parts: it changes a body it added itself.
    let templateComponents: array<ref<IComponent>> = BodyTweaksService.TemplateParts(template);
    let appearanceComponents: array<ref<IComponent>>;
    let appearance: ref<EntityBuilderAppearanceWrapper> = builder.GetAppearance();
    if IsDefined(appearance) { appearanceComponents = appearance.GetComponents(); }
    let isBig: Bool = BodyTweaksService.HasRig(templateComponents, BodyTweaksService.BigRig())
      || BodyTweaksService.HasRig(appearanceComponents, BodyTweaksService.BigRig()) || (isRebuild && watched.m_isBig);
    // The skeleton of a man being rebuilt was checked by WatchRebuild.
    if !isBig && !BodyTweaksService.HasRig(templateComponents, BodyTweaksService.AverageRig())
      && !BodyTweaksService.HasRig(appearanceComponents, BodyTweaksService.AverageRig()) && !isRebuild {
      this.CountReason("another skeleton: woman, child or heavy man", builder.GetAppearanceName());
      return;
    }

    this.CountGarmentData(builder);
    // Clear the flag before ShowBody: a man whose torso is created there already changes his body inside it.
    this.m_isCounted = false;
    if this.m_clothing > 0 { this.ShowBody(builder, seed, isBig); }
    if !this.HasChoice(isBig) { return; }

    let added: array<ref<IComponent>>;
    let dependencies: array<entVisualControllerDependency>;
    this.ChangeBodies(templateComponents, isBig, seed, added, dependencies);
    for component in added { template.AddComponent(component); }
    let addedCount: Int32 = ArraySize(added);

    if IsDefined(appearance) {
      ArrayClear(added);
      this.ChangeBodies(appearanceComponents, isBig, seed, added, dependencies);
      for component in added { appearance.AddComponent(component); }
      addedCount += ArraySize(added);
    }

    if ArraySize(dependencies) == 0 { return; }
    this.m_componentsAdded += addedCount;
    BodyTweaksService.AddDependencies(templateComponents, dependencies);
    BodyTweaksService.AddDependencies(appearanceComponents, dependencies);
  }

  // A new look for someone who already exists has no entity part. Codeware may crash when asked for the components of a missing part.
  private static func TemplateParts(template: ref<EntityBuilderTemplateWrapper>) -> array<ref<IComponent>> {
    let none: array<ref<IComponent>>;
    if !IsDefined(template) || !IsDefined(template.GetEntity()) { return none; }
    return template.GetComponents();
  }

  // Stored first, because functions that take a reference can misread a result that is passed on directly.
  private static func HashOf(id: EntityID) -> Uint64 {
    let stored: EntityID = id;
    return EntityID.ToHash(stored);
  }

  // Empty if this man may be changed.
  private static func WhyNot(puppet: ref<NPCPuppet>, out isBig: Bool) -> String {
    if !IsDefined(puppet) { return "nobody in the crosshair"; }
    if BodyTweaksService.IsYoung(TDBID.ToStringDEBUG(puppet.GetRecordID()))
      || BodyTweaksService.IsYoung(NameToString(puppet.GetCurrentAppearanceName())) { return "name of a teenager, youngster or child"; }
    let components: array<ref<IComponent>> = puppet.GetComponents();
    isBig = BodyTweaksService.HasRig(components, BodyTweaksService.BigRig());
    if !isBig && !BodyTweaksService.HasRig(components, BodyTweaksService.AverageRig()) { return "another skeleton: woman, child or heavy man"; }
    return "";
  }

  private cb func OnEntityAttached(event: ref<EntityLifecycleEvent>) {
    let puppet: ref<NPCPuppet> = event.GetEntity() as NPCPuppet;
    if !IsDefined(puppet) { return; }
    RWLock.Acquire(this.m_peopleLock);
    ArrayPush(this.m_people, puppet);
    if ArraySize(this.m_people) > 2000 { this.ForgetGone(); }
    RWLock.Release(this.m_peopleLock);
  }

  // Only while the list is locked.
  private func ForgetGone() -> Void {
    let left: array<wref<NPCPuppet>>;
    for person in this.m_people {
      let puppet: ref<NPCPuppet> = person;
      if IsDefined(puppet) { ArrayPush(left, person); }
    }
    this.m_people = left;
  }

  // Everyone around V whose look may be built again. The dead and people in vehicles are left alone. The game's own search is
  // made for aiming and misses people, so the list of those who appeared comes first.
  public func MenNearby(player: ref<GameObject>, distance: Float) -> array<ref<GameObject>> {
    let men: array<ref<GameObject>>;
    let people: array<ref<NPCPuppet>>;
    RWLock.Acquire(this.m_peopleLock);
    this.ForgetGone();
    for person in this.m_people {
      let known: ref<NPCPuppet> = person;
      if IsDefined(known) && !ArrayContains(people, known) { ArrayPush(people, known); }
    }
    RWLock.Release(this.m_peopleLock);
    let listed: Int32 = ArraySize(people);

    let query: TargetSearchQuery = TSQ_ALL();
    query.testedSet = TargetingSet.Complete;
    query.maxDistance = distance;
    query.filterObjectByDistance = true;
    query.includeSecondaryTargets = false;
    query.ignoreInstigator = true;
    let parts: array<TS_TargetPartInfo>;
    GameInstance.GetTargetingSystem(player.GetGame()).GetTargetParts(player, query, parts);
    let searched: array<ref<NPCPuppet>>;
    for part in parts {
      let seen: ref<NPCPuppet> = TS_TargetPartInfo.GetComponent(part).GetEntity() as NPCPuppet;
      if IsDefined(seen) && !ArrayContains(searched, seen) { ArrayPush(searched, seen); }
      if IsDefined(seen) && !ArrayContains(people, seen) { ArrayPush(people, seen); }
    }

    let here: Vector4 = player.GetWorldPosition();
    let near: Int32 = 0;
    let unfit: Int32 = 0;
    let others: Int32 = 0;
    let missed: Int32 = 0;
    for puppet in people {
      if puppet.IsAttached() && Vector4.Distance(here, puppet.GetWorldPosition()) <= distance {
        near += 1;
        let isBig: Bool;
        if !ScriptedPuppet.IsAlive(puppet) || VehicleComponent.IsMountedToVehicle(puppet.GetGame(), puppet) {
          unfit += 1;
        } else {
          if NotEquals(BodyTweaksService.WhyNot(puppet, isBig), "") {
            others += 1;
          } else {
            let man: ref<GameObject> = puppet;
            ArrayPush(men, man);
            if !ArrayContains(searched, puppet) { missed += 1; }
          }
        }
      }
    }
    this.m_searchNote = s"\(listed) people in the list, \(ArraySize(people) - listed) more from the game's search, \(near) near, of them \(unfit) dead or in vehicles, \(others) women, youngsters and other bodies, \(ArraySize(men)) men, \(missed) of whom the game's search missed";
    return men;
  }

  // How the last search went, for the history.
  public func SearchNote() -> String { return this.m_searchNote; }

  // Remember this man, so that his next rebuild is recognised. Returns why he must be left alone, or an empty text. "busy": later,
  // because someone with the same look is being built, and the game does not say for whom it builds.
  public func WatchRebuild(target: ref<GameObject>, ticket: Int32) -> String {
    let puppet: ref<NPCPuppet> = target as NPCPuppet;
    let isBig: Bool;
    let reason: String = BodyTweaksService.WhyNot(puppet, isBig);
    if NotEquals(reason, "") { return reason; }
    let man: ref<WatchedMan> = new WatchedMan();
    man.m_ticket = ticket;
    man.m_puppet = puppet;
    man.m_id = BodyTweaksService.HashOf(puppet.GetEntityID());
    man.m_look = puppet.GetCurrentAppearanceName();
    man.m_template = puppet.GetTemplatePath();
    man.m_isBig = isBig;
    let isBusy: Bool = false;
    RWLock.Acquire(this.m_lock);
    for other in this.m_watched {
      if other.m_puppet == puppet || (Equals(other.m_look, man.m_look) && Equals(other.m_template, man.m_template)) { isBusy = true; }
    }
    if !isBusy { ArrayPush(this.m_watched, man); }
    RWLock.Release(this.m_lock);
    return isBusy ? "busy" : "";
  }

  // By number, not by entity ID: the IDs that came back from the menu matched nobody (2026-12-29).
  private func Watched(ticket: Int32) -> ref<WatchedMan> {
    for man in this.m_watched { if man.m_ticket == ticket { return man; } }
    return null;
  }

  public func StopWatching(ticket: Int32) -> Void {
    let man: ref<WatchedMan> = this.Watched(ticket);
    if IsDefined(man) { ArrayRemove(this.m_watched, man); }
  }

  // How often he was given a look since WatchRebuild.
  public func Rebuilds(ticket: Int32) -> Int32 {
    let man: ref<WatchedMan> = this.Watched(ticket);
    if !IsDefined(man) { return 0; }
    return man.m_rebuilds;
  }

  public func IsApplied(ticket: Int32) -> Bool {
    let man: ref<WatchedMan> = this.Watched(ticket);
    return IsDefined(man) && man.m_isApplied;
  }

  // For the history.
  public func RebuildNote(ticket: Int32) -> String {
    let man: ref<WatchedMan> = this.Watched(ticket);
    if !IsDefined(man) { return s"number \(ticket) is not watched, \(ArraySize(this.m_watched)) others are"; }
    let now: String = IsDefined(man.m_puppet) ? s"\(BodyTweaksService.HashOf(man.m_puppet.GetEntityID()))" : "gone";
    return s"rebuilds \(man.m_rebuilds), settings used: \(man.m_isApplied), ID \(man.m_id), now \(now)";
  }

  // Sent when a new look joins someone who already exists. Unlike the build itself, this names him.
  private cb func OnEntityReassemble(event: ref<EntityLifecycleEvent>) {
    let puppet: ref<NPCPuppet> = event.GetEntity() as NPCPuppet;
    if !IsDefined(puppet) { return; }
    RWLock.Acquire(this.m_lock);
    for man in this.m_watched { if man.m_puppet == puppet { man.m_rebuilds += 1; } }
    RWLock.Release(this.m_lock);
  }

  // The watched man who gets his own look again, or null. Such a build has no entity ID and no entity part.
  private func WatchedFor(builder: ref<EntityBuilderWrapper>, template: ref<EntityBuilderTemplateWrapper>) -> ref<WatchedMan> {
    if ArraySize(this.m_watched) == 0 || EntityID.IsDefined(builder.GetEntityID()) { return null; }
    if !IsDefined(template) || IsDefined(template.GetEntity()) || !IsDefined(template.GetResource()) { return null; }
    let appearance: ref<EntityBuilderAppearanceWrapper> = builder.GetAppearance();
    // Codeware can crash when asked for the components of an unfinished part.
    if !IsDefined(appearance) || !IsDefined(appearance.GetResource()) || !IsDefined(appearance.GetDefinition()) { return null; }
    let path: ResRef = template.GetResource().path;
    for man in this.m_watched {
      if Equals(man.m_look, builder.GetAppearanceName()) && Equals(man.m_template, path) { return man; }
    }
    return null;
  }

  // Women, children, big and heavy men have skeletons of their own. Everyone but average and big men is left alone.
  private static func AverageRig() -> ResRef {
    return r"base\\characters\\base_entities\\man_base\\deformations_rigs\\man_base_deformations.rig";
  }

  private static func BigRig() -> ResRef {
    return r"base\\characters\\base_entities\\man_big\\deformations_rigs\\man_big_deformations.rig";
  }

  private static func HasRig(components: array<ref<IComponent>>, rig: ResRef) -> Bool {
    for component in components {
      let animated: ref<AnimatedComponent> = component as AnimatedComponent;
      if IsDefined(animated) && Equals(component.GetName(), n"deformations") && Equals(ResourceRef.GetPath(animated.rig), rig) { return true; }
    }
    return false;
  }

  // Adults only: these crowd groups keep their bodies and clothes.
  private static func IsYoung(name: String) -> Bool {
    let lower: String = StrLower(name);
    return StrContains(lower, "teen") || StrContains(lower, "young") || StrContains(lower, "slacker")
      || StrContains(lower, "kid") || StrContains(lower, "child")
      // The Hunt: the kidnapped boys. Their look and record names do not say so.
      || StrContains(lower, "sq021") || StrContains(lower, "randy");
  }

  // Bodies of a kind of their own: heavy or old men, Maelstrom, androids, cyberware legs. A second body would show through.
  private static func OtherBodies() -> array<ResRef> {
    return [
      r"base\\characters\\common\\base_bodies\\man_average\\t0_000_maf_base__full.mesh",
      r"base\\characters\\common\\base_bodies\\man_average\\t0_000_maf_base__full_cyberware.mesh",
      r"base\\characters\\common\\base_bodies\\man_average\\t0_000_mao_base__full.mesh",
      r"base\\characters\\common\\base_bodies\\man_average\\_old_to_delete\\t0_001_ma_base_hq__full.mesh",
      r"base\\characters\\common\\base_bodies\\man_average\\_old_to_delete\\t0_001_ma_base_hq__torso.mesh",
      r"base\\characters\\common\\base_bodies\\man_average\\custom\\q001_scav_man\\t0_000_ma_base__full_q001_scav_man.mesh",
      r"base\\characters\\common\\base_bodies\\man_average\\cyberware\\maelstroms\\t0_005_ma_maelstrom__torso.mesh",
      r"base\\characters\\common\\base_bodies\\man_average\\cyberware\\maelstroms\\t0_005_ma_maelstrom__torso2.mesh",
      r"base\\characters\\common\\base_bodies\\man_average\\droid\\t0_007_ma_droid__heavy.mesh",
      r"base\\characters\\common\\base_bodies\\man_average\\droid\\l0_007_ma_droid__heavy.mesh",
      r"base\\characters\\garment\\citizen_casual\\legs\\l0_005_tights__ndr_chasis\\l0_005_ma_tights__ndr_chasis.mesh",
      r"base\\characters\\garment\\citizen_casual\\legs\\l0_006_tights__psycho\\l0_001_ma_tights__psycho_feet.mesh",
      r"base\\characters\\garment\\citizen_casual\\legs\\l0_006_tights__psycho\\l0_006_ma_tights__psycho.mesh",
      r"base\\characters\\garment\\citizen_casual\\torso\\t0_005_body__t_bug\\t0_005_ma_body__t_bug.mesh",
      r"base\\characters\\garment\\citizen_casual\\torso\\t0_007_body__ndr_chasis\\t0_007_ma_body__ndr_chasis_torso.mesh",
      r"base\\characters\\garment\\gang_valentino\\legs\\l0_007_tights__a0_005_cyber\\l0_007_ma_tights__body.mesh",
      r"base\\characters\\garment\\gang_voodoo\\torso\\t0_006_full__queen\\t0_006_ma_full__queen.mesh",
      r"base\\characters\\main_npc\\maelstrom_sergeant\\t0_001_ma_body__maelstrom_sergeant.mesh",
      r"base\\characters\\main_npc\\psycho\\l0_001_ma_tights__psycho.mesh",
      r"base\\characters\\main_npc\\psycho\\t0_002_ma_body__psycho.mesh",
      r"base\\characters\\main_npc\\silverhand\\t0_001_ma_body__silverhand.mesh"
    ];
  }

  // What a separate arm mesh covers. Left upper arm 1, forearm 2, hand 4. Right 8, 16, 32. Added to that: 64 its upper arm
  // is skin, 128 it has the six skin tones, 256 a complete arm in three parts. 0 for meshes not listed.
  private static func ArmCover(part: ref<entSkinnedMeshComponent>) -> Int32 {
    if !IsDefined(part) { return 0; }
    let path: ResRef = ResourceAsyncRef.GetPath(part.mesh);
    if Equals(path, r"base\\characters\\common\\base_bodies\\man_average\\_old_to_delete\\a0_000_ma_base__full_l.mesh") { return 455; }
    if Equals(path, r"base\\characters\\common\\base_bodies\\man_average\\arms_hq\\a0_001_ma_base_hq__l.mesh") { return 455; }
    if Equals(path, r"base\\characters\\common\\base_bodies\\man_average\\arms_hq\\a0_001_ma_base_hq__l_hql.mesh") { return 455; }
    if Equals(path, r"base\\characters\\common\\base_bodies\\man_average\\_old_to_delete\\a0_000_ma_base__full_r.mesh") { return 504; }
    if Equals(path, r"base\\characters\\common\\base_bodies\\man_average\\arms_hq\\a0_001_ma_base_hq__r.mesh") { return 504; }
    if Equals(path, r"base\\characters\\common\\base_bodies\\man_average\\arms_hq\\a0_001_ma_base_hq__r_hql.mesh") { return 504; }
    if Equals(path, r"base\\characters\\common\\base_bodies\\man_average\\cyberware\\corp_arasaka\\a0_006_ma_arasaka__arms\\a0_006_ma_arasaka__arms.mesh") { return 63; }
    if Equals(path, r"base\\characters\\common\\base_bodies\\man_average\\cyberware\\corp_arasaka\\a0_006_ma_arasaka__arms\\a0_006_ma_arasaka__arms_body.mesh") { return 201; }
    if Equals(path, r"base\\characters\\common\\base_bodies\\man_average\\cyberware\\maelstroms\\a0_005_ma_maelstrom__arms.mesh") { return 18; }
    if Equals(path, r"base\\characters\\common\\base_bodies\\man_average\\cyberware\\maelstroms\\a0_005_ma_maelstrom__arms_big.mesh") { return 18; }
    if Equals(path, r"base\\characters\\common\\base_bodies\\man_average\\cyberware\\maelstroms\\a0_005_ma_maelstrom__arms2.mesh") { return 54; }
    if Equals(path, r"base\\characters\\common\\base_bodies\\man_average\\cyberware\\maelstroms\\a0_005_ma_maelstrom__arms_cyberwere.mesh") { return 54; }
    if Equals(path, r"base\\characters\\common\\base_bodies\\man_average\\cyberware\\maelstroms\\a0_005_ma_maelstrom__arms_cyberwere_big.mesh") { return 54; }
    if Equals(path, r"base\\characters\\garment\\citizen_casual\\arms\\a0_002_arms__cyberarm\\a0_002_ma_arms__cyberarm_forearm_l.mesh") { return 6; }
    if Equals(path, r"base\\characters\\garment\\citizen_casual\\arms\\a0_002_arms__cyberarm\\a0_002_ma_arms__cyberarm_forearm_r.mesh") { return 48; }
    if Equals(path, r"base\\characters\\garment\\citizen_casual\\arms\\a0_002_arms__cyberarm\\a0_002_ma_arms__cyberarm_l.mesh") { return 7; }
    if Equals(path, r"base\\characters\\garment\\citizen_casual\\arms\\a0_002_arms__cyberarm\\a0_002_ma_arms__cyberarm_r.mesh") { return 56; }
    if Equals(path, r"base\\characters\\garment\\citizen_casual\\arms\\a0_003_arms__cyberarm\\a0_003_ma_arms__cyberarm.mesh") { return 48; }
    if Equals(path, r"base\\characters\\garment\\citizen_casual\\arms\\a0_003_arms__cyberarm\\a0_003_ma_arms__cyberarm_left.mesh") { return 6; }
    if Equals(path, r"base\\characters\\garment\\citizen_casual\\arms\\a0_003_arms__cyberarm\\a0_003_ma_arms__flesh.mesh") { return 200; }
    if Equals(path, r"base\\characters\\garment\\citizen_casual\\arms\\a0_003_arms__cyberarm\\a0_003_ma_arms__flesh_left.mesh") { return 193; }
    if Equals(path, r"base\\characters\\garment\\citizen_casual\\arms\\a0_004_arms__cyber_mlstrm\\a0_004_ma_arms__body_mlstrm.mesh") { return 201; }
    if Equals(path, r"base\\characters\\garment\\citizen_casual\\arms\\a0_004_arms__cyber_mlstrm\\a0_004_ma_arms__cyber_mlstrm.mesh") { return 54; }
    if Equals(path, r"base\\characters\\garment\\citizen_casual\\arms\\a0_009_arms__strongarms\\a0_009_ma_arms__strongarms_arm_l.mesh") { return 130; }
    if Equals(path, r"base\\characters\\garment\\citizen_casual\\arms\\a0_009_arms__strongarms\\a0_009_ma_arms__strongarms_arm_r.mesh") { return 144; }
    if Equals(path, r"base\\characters\\garment\\citizen_casual\\arms\\a0_009_arms__strongarms\\a0_009_ma_arms__strongarms_l.mesh") { return 6; }
    if Equals(path, r"base\\characters\\garment\\citizen_casual\\arms\\a0_009_arms__strongarms\\a0_009_ma_arms__strongarms_r.mesh") { return 48; }
    if Equals(path, r"base\\characters\\garment\\citizen_casual\\arms\\a0_010_arms__netwatch\\a0_010_ma_arms__netwatch.mesh") { return 18; }
    if Equals(path, r"base\\characters\\garment\\citizen_casual\\arms\\a0_010_arms__netwatch\\a0_010_ma_arms__netwatch_body.mesh") { return 255; }
    if Equals(path, r"base\\characters\\main_npc\\netwatch_agent\\a0_001_ma_arms__netwatch_agent.mesh") { return 18; }
    if Equals(path, r"base\\characters\\main_npc\\netwatch_agent\\a0_001_ma_arms__netwatch_agent_body.mesh") { return 237; }
    if Equals(path, r"base\\characters\\garment\\corp_arasaka\\arms\\a0_007_arms__psycho\\a0_007_ma_arms__psycho.mesh") { return 54; }
    if Equals(path, r"base\\characters\\garment\\corp_arasaka\\arms\\a0_007_arms__psycho\\a0_007_ma_arms__psycho_open.mesh") { return 54; }
    if Equals(path, r"base\\characters\\main_npc\\psycho\\a0_001_ma_arms__psycho.mesh") { return 54; }
    if Equals(path, r"base\\characters\\garment\\gang_valentino\\arms\\a0_005_arms__plated\\a0_005_ma_arms__plated.mesh") { return 6; }
    if Equals(path, r"base\\characters\\garment\\gang_valentino\\arms\\a0_005_arms__plated\\a0_005_ma_arms__plated_right.mesh") { return 48; }
    if Equals(path, r"base\\characters\\garment\\gang_valentino\\arms\\a0_005_arms__plated\\a0_005_ma_arms__plated_elbow.mesh") { return 2; }
    if Equals(path, r"base\\characters\\garment\\gang_valentino\\arms\\a0_005_arms__plated\\a0_005_ma_arms__plated_elbow_right.mesh") { return 16; }
    if Equals(path, r"base\\characters\\garment\\gang_valentino\\arms\\a0_005_arms__plated\\a0_005_ma_arms__plated_elbow_right_hql.mesh") { return 16; }
    if Equals(path, r"base\\characters\\garment\\gang_valentino\\arms\\a0_005_arms__plated\\a0_005_ma_arms__plated_elbow_skin_forearm.mesh") { return 134; }
    if Equals(path, r"base\\characters\\garment\\gang_valentino\\arms\\a0_005_arms__plated\\a0_005_ma_arms__plated_elbow_skin_forearm_right.mesh") { return 176; }
    if Equals(path, r"base\\characters\\garment\\gang_valentino\\arms\\a0_005_arms__plated\\a0_005_ma_arms__plated_elbow_skin_forearm_right_hql.mesh") { return 176; }
    if Equals(path, r"base\\characters\\garment\\gang_valentino\\arms\\a0_005_arms__plated\\a0_005_ma_arms__plated_fist.mesh") { return 4; }
    if Equals(path, r"base\\characters\\garment\\gang_valentino\\arms\\a0_005_arms__plated\\a0_005_ma_arms__plated_fist_right.mesh") { return 32; }
    if Equals(path, r"base\\characters\\garment\\gang_valentino\\arms\\a0_005_arms__plated\\a0_005_ma_arms__plated_skin_arm.mesh") { return 193; }
    if Equals(path, r"base\\characters\\garment\\gang_valentino\\arms\\a0_005_arms__plated\\a0_005_ma_arms__plated_skin_arm_right.mesh") { return 200; }
    if Equals(path, r"base\\characters\\garment\\gang_valentino\\arms\\a0_005_arms__plated\\a0_005_ma_arms__plated_skin_arm_right_hql.mesh") { return 200; }
    // The same for big men.
    if Equals(path, r"base\\characters\\common\\base_bodies\\man_big\\_old_to_delete\\a0_000_mb_base__full_l.mesh") { return 455; }
    if Equals(path, r"base\\characters\\common\\base_bodies\\man_big\\arms_hq\\a0_001_mb_base_hq__l.mesh") { return 455; }
    if Equals(path, r"base\\characters\\common\\base_bodies\\man_big\\_old_to_delete\\a0_000_mb_base__full_r.mesh") { return 504; }
    if Equals(path, r"base\\characters\\common\\base_bodies\\man_big\\arms_hq\\a0_001_mb_base_hq__r.mesh") { return 504; }
    if Equals(path, r"base\\characters\\common\\base_bodies\\man_big\\cyberware\\maelstroms\\a0_005_mb_maelstrom__arms.mesh") { return 18; }
    if Equals(path, r"base\\characters\\common\\base_bodies\\man_big\\cyberware\\maelstroms\\a0_005_mb_maelstrom__arms_cyberware.mesh") { return 54; }
    if Equals(path, r"base\\characters\\garment\\citizen_casual\\arms\\a0_004_arms__cyber_mlstrm\\a0_004_mb_arms__body_mlstrm.mesh") { return 201; }
    if Equals(path, r"base\\characters\\garment\\citizen_casual\\arms\\a0_004_arms__cyber_mlstrm\\a0_004_mb_arms__cyber_mlstrm.mesh") { return 54; }
    if Equals(path, r"base\\characters\\garment\\citizen_casual\\arms\\a0_009_arms__strongarms\\a0_009_mb_arms__strongarms_arm_l.mesh") { return 130; }
    if Equals(path, r"base\\characters\\garment\\citizen_casual\\arms\\a0_009_arms__strongarms\\a0_009_mb_arms__strongarms_arm_r.mesh") { return 144; }
    if Equals(path, r"base\\characters\\garment\\citizen_casual\\arms\\a0_009_arms__strongarms\\a0_009_mb_arms__strongarms_l.mesh") { return 6; }
    if Equals(path, r"base\\characters\\garment\\citizen_casual\\arms\\a0_009_arms__strongarms\\a0_009_mb_arms__strongarms_p_link_l.mesh") { return 6; }
    if Equals(path, r"base\\characters\\garment\\citizen_casual\\arms\\a0_009_arms__strongarms\\a0_009_mb_arms__strongarms_r.mesh") { return 48; }
    if Equals(path, r"base\\characters\\garment\\gang_valentino\\arms\\a0_005_arms__plated\\a0_005_mb_arms__plated.mesh") { return 6; }
    if Equals(path, r"base\\characters\\garment\\gang_valentino\\arms\\a0_005_arms__plated\\a0_005_mb_arms__plated_right.mesh") { return 48; }
    if Equals(path, r"base\\characters\\garment\\gang_valentino\\arms\\a0_005_arms__plated\\a0_005_mb_arms__plated_elbow.mesh") { return 2; }
    if Equals(path, r"base\\characters\\garment\\gang_valentino\\arms\\a0_005_arms__plated\\a0_005_mb_arms__plated_elbow_right.mesh") { return 16; }
    if Equals(path, r"base\\characters\\garment\\gang_valentino\\arms\\a0_005_arms__plated\\a0_005_mb_arms__plated_elbow_skin_forearm.mesh") { return 134; }
    if Equals(path, r"base\\characters\\garment\\gang_valentino\\arms\\a0_005_arms__plated\\a0_005_mb_arms__plated_elbow_skin_forearm_right.mesh") { return 176; }
    if Equals(path, r"base\\characters\\garment\\gang_valentino\\arms\\a0_005_arms__plated\\a0_005_mb_arms__plated_fist.mesh") { return 4; }
    if Equals(path, r"base\\characters\\garment\\gang_valentino\\arms\\a0_005_arms__plated\\a0_005_mb_arms__plated_fist_right.mesh") { return 32; }
    if Equals(path, r"base\\characters\\garment\\gang_valentino\\arms\\a0_005_arms__plated\\a0_005_mb_arms__plated_skin_arm.mesh") { return 193; }
    if Equals(path, r"base\\characters\\garment\\gang_valentino\\arms\\a0_005_arms__plated\\a0_005_mb_arms__plated_skin_arm_right.mesh") { return 200; }
    return 0;
  }

  private static func Has(bits: Int32, bit: Int32) -> Bool { return (bits & bit) != 0; }

  // Arms of single characters, which the list above does not know. Decorations and overlays on an arm do not count.
  private static func IsUnknownArm(component: ref<IComponent>) -> Bool {
    let name: String = NameToString(component.GetName());
    if !StrBeginsWith(name, "a0_") || BodyTweaksService.ArmCover(component as entSkinnedMeshComponent) != 0 { return false; }
    return !StrContains(name, "nails") && !StrContains(name, "_dec_") && !StrContains(name, "tattoo") && !StrContains(name, "scars")
      && !StrContains(name, "bandage") && !StrContains(name, "shoulders") && !StrContains(name, "_skin") && !StrContains(name, "blade")
      && !StrContains(name, "strongarms_cyb");
  }

  // The parts the body has to show, because nothing else covers them on both sides: upper arms 1, forearms 2, hands 4.
  // -1 if one side is cyberware and the other is missing: the body can only show both.
  private static func ArmGaps(components: array<ref<IComponent>>, bodyMask: Uint64, withHands: Bool) -> Int32 {
    let covered: Int32 = 0;
    let skin: Int32 = 0;
    for component in components {
      let cover: Int32 = BodyTweaksService.ArmCover(component as entSkinnedMeshComponent);
      covered = covered | cover;
      if BodyTweaksService.Has(cover, 64) { skin = skin | cover; }
    }
    let gaps: Int32 = 0;
    let bodyBits: array<Uint64> = [256ul, 512ul, 1024ul];
    let left: Int32 = 1;
    let i: Int32 = 0;
    while i < 3 {
      let hasLeft: Bool = BodyTweaksService.Has(covered, left);
      let hasRight: Bool = BodyTweaksService.Has(covered, left * 8);
      if (!hasLeft || !hasRight) && (i < 2 || withHands) {
        let isSkin: Bool = BodyTweaksService.Has(skin, hasLeft ? left : left * 8);
        if (hasLeft || hasRight) && !isSkin && (bodyMask & bodyBits[i]) == 0ul { return -1; }
        gaps = gaps | left;
      }
      left = left * 2;
      i += 1;
    }
    return gaps;
  }

  // Sleeves hide parts of the arms below them. Without sleeves they have to be visible again.
  private static func ShowArms(components: array<ref<IComponent>>, skin: CName, withHands: Bool) -> Void {
    let others: Int32 = 0;
    for component in components {
      let cover: Int32 = BodyTweaksService.ArmCover(component as entSkinnedMeshComponent);
      if !BodyTweaksService.Has(cover, 256) { others = others | cover; }
    }
    let dependencies: array<entVisualControllerDependency>;
    for component in components {
      let part: ref<entSkinnedMeshComponent> = component as entSkinnedMeshComponent;
      let cover: Int32 = BodyTweaksService.ArmCover(part);
      if cover != 0 {
        if BodyTweaksService.Has(cover, 256) {
          // Upper arm, forearm and hand at four detail levels, unless cyberware takes their place.
          let side: Int32 = BodyTweaksService.Has(cover, 1) ? 1 : 8;
          if !BodyTweaksService.Has(others, side) { part.chunkMask = part.chunkMask | 585ul; }
          if !BodyTweaksService.Has(others, side * 2) { part.chunkMask = part.chunkMask | 1170ul; }
          if !BodyTweaksService.Has(others, side * 4) && withHands { part.chunkMask = part.chunkMask | 2340ul; }
        } else {
          part.chunkMask = 18446744073709551615ul;
        }
        BodyTweaksService.DetachGarmentData(part);
        if BodyTweaksService.Has(cover, 128) && BodyTweaksService.IsPlainTone(skin)
          && BodyTweaksService.IsPlainTone(BodyTweaksService.BaseTone(part.meshAppearance)) { part.meshAppearance = skin; }
        BodyTweaksService.AddDependency(part, dependencies);
      }
    }
    if ArraySize(dependencies) > 0 { BodyTweaksService.AddDependencies(components, dependencies); }
  }

  // Overalls worn around the waist count as trousers, although their names begin like those of tops.
  private static func IsLowered(name: String) -> Bool {
    return StrContains(name, "racing_suit_takeoff") || StrContains(name, "racing_suit_pants");
  }

  private func CountReason(reason: String, look: CName) -> Void {
    if ArraySize(this.m_reasonLooks) < 1000 && !ArrayContains(this.m_reasonLooks, look) {
      ArrayPush(this.m_reasonLooks, look);
      ArrayPush(this.m_lookReasons, reason);
    }
    let i: Int32 = ArrayFindFirst(this.m_reasons, reason);
    if i >= 0 { this.m_reasonCounts[i] += 1; return; }
    ArrayPush(this.m_reasons, reason);
    ArrayPush(this.m_reasonCounts, 1);
  }

  // The base tone of an aged, censored or naked skin, or the skin itself.
  private static func BaseTone(skin: CName) -> CName {
    // No body has a skin of this name. The game falls back to the first one, which is this.
    if Equals(skin, n"default") || Equals(skin, n"None") { return n"01_ca_pale"; }
    let name: String = NameToString(skin);
    let tones: array<CName> = [n"01_ca_pale", n"02_ca_limestone", n"03_ca_senna", n"04_ca_almond", n"05_bl_espresso", n"06_bl_dark"];
    for tone in tones {
      if StrBeginsWith(name, NameToString(tone) + "_old") || StrBeginsWith(name, NameToString(tone) + "_censored")
        || StrBeginsWith(name, NameToString(tone) + "_naked") { return tone; }
    }
    return skin;
  }

  // Some looks have no torso under their clothes. They get the game's body, which ChangeBody then replaces like any other.
  // Null if it would not fit: the man stays dressed.
  private func CreateBody(components: array<ref<IComponent>>, skin: CName, look: CName, out fromIndex: Int32) -> ref<entSkinnedMeshComponent> {
    let donor: ref<entSkinnedMeshComponent>;
    let i: Int32 = 0;
    while i < ArraySize(components) {
      let part: ref<entSkinnedMeshComponent> = components[i] as entSkinnedMeshComponent;
      if IsDefined(part) {
        let path: ResRef = ResourceAsyncRef.GetPath(part.mesh);
        for other in this.m_otherBodies {
          if Equals(path, other) { this.CountReason("has another kind of body", look); return null; }
        }
        let name: String = NameToString(part.name);
        let binding: ref<entSkinningBinding> = part.skinning as entSkinningBinding;
        // Collars and long coats hang on small skeletons of their own.
        if !IsDefined(donor) && IsDefined(binding) && Equals(binding.bindName, n"root") && (StrBeginsWith(name, "t0_")
          || StrBeginsWith(name, "a0_") || StrBeginsWith(name, "l1_") || StrBeginsWith(name, "s1_") || StrBeginsWith(name, "t1_")) {
          donor = part;
          fromIndex = i;
        }
      }
      i += 1;
    }
    if !IsDefined(donor) { this.CountReason("no torso, and nothing to attach one to", look); return null; }
    let skins: array<CName> = this.m_original.Skins();
    if !ArrayContains(skins, skin) { this.CountReason("no torso, and no body skin for the head", look); return null; }

    for component in components {
      let part: ref<entSkinnedMeshComponent> = component as entSkinnedMeshComponent;
      if IsDefined(part) {
        let path: ResRef = ResourceAsyncRef.GetPath(part.mesh);
        if Equals(path, BodyTweaksService.Collar()) || (this.m_clothing >= 2 && Equals(path, BodyTweaksService.Calves())) { BodyTweaksService.Hide(part); }
      }
    }
    let created: array<ref<IComponent>>;
    let unused: array<entVisualControllerDependency>;
    BodyTweaksService.AddPart(donor, BodyTweaksService.Average(), 0ul, n"_mnbt_torso", created, unused);
    let body: ref<entSkinnedMeshComponent> = created[0] as entSkinnedMeshComponent;
    body.meshAppearance = skin;
    body.isEnabled = true;
    this.m_bodiesAdded += 1;
    return body;
  }

  // A number from 0 to count - 1 that is always the same for this man. Each decision needs a factor of its own: with the
  // plain seed, erect men (even seeds) would only ever get every second model, and always the same bodies.
  private static func Draw(seed: Uint64, factor: Uint64, count: Int32) -> Int32 {
    // The largest prime below 2^32, so the product fits into 64 bits.
    let mixed: Uint64 = ((seed % 4294967291ul) * factor) % 4294967291ul;
    return Cast<Int32>(mixed % Cast<Uint64>(count));
  }

  // The tone for a mesh that only has the plain ones. "npc_02_black_dirt" is a dark skin, for example.
  private static func NearestTone(skin: CName, headSkin: CName) -> CName {
    let name: String = NameToString(skin);
    let tones: array<CName> = [n"01_ca_pale", n"02_ca_limestone", n"03_ca_senna", n"04_ca_almond", n"05_bl_espresso", n"06_bl_dark"];
    let words: array<String> = ["_pale", "_limestone", "_senna", "_almond", "_espresso", "_black"];
    let i: Int32 = 0;
    while i < 6 {
      if StrBeginsWith(name, NameToString(tones[i])) || (StrBeginsWith(name, "npc_") && StrContains(name, words[i])) { return tones[i]; }
      i += 1;
    }
    return BodyTweaksService.IsPlainTone(headSkin) ? headSkin : BodyTweaksService.BaseTone(skin);
  }

  // The mesh this man gets: from the pools the user marked. The seed makes the same man always get the same one.
  // When nothing is marked, the best mesh that was found is used, as before.
  // Models with a single skin tone go to men of that tone, and to others only if nothing else is ticked.
  private func PickGenital(seed: Uint64, tone: CName, out isErect: Bool) -> ref<GenitalSource> {
    if this.m_genitalMode == 0 || ArraySize(this.m_genitals) == 0 { return null; }
    let erect: array<ref<GenitalSource>>;
    let flaccid: array<ref<GenitalSource>>;
    let otherErect: array<ref<GenitalSource>>;
    let otherFlaccid: array<ref<GenitalSource>>;
    for source in this.m_genitals {
      let suits: Bool = Equals(source.m_tone, n"") || Equals(source.m_tone, n"None") || Equals(source.m_tone, tone);
      if source.m_kind == 1 { if suits { ArrayPush(erect, source); } else { ArrayPush(otherErect, source); } }
      if source.m_kind == 2 { if suits { ArrayPush(flaccid, source); } else { ArrayPush(otherFlaccid, source); } }
    }
    if ArraySize(erect) == 0 { erect = otherErect; }
    if ArraySize(flaccid) == 0 { flaccid = otherFlaccid; }
    let pool: array<ref<GenitalSource>>;
    if this.m_genitalMode == 2 {
      pool = erect; isErect = true;
      if ArraySize(erect) == 0 { pool = flaccid; isErect = false; }
    } else if this.m_genitalMode == 3 {
      pool = flaccid; isErect = false;
      if ArraySize(flaccid) == 0 { pool = erect; isErect = true; }
    } else {
      if ArraySize(erect) == 0 && ArraySize(flaccid) == 0 { isErect = false; }
      else if ArraySize(erect) == 0 { pool = flaccid; isErect = false; }
      else if ArraySize(flaccid) == 0 { pool = erect; isErect = true; }
      else if BodyTweaksService.Draw(seed, 1640531527ul, 2) == 0 { pool = erect; isErect = true; }
      else { pool = flaccid; isErect = false; }
    }
    if ArraySize(pool) == 0 { return this.MostDetailed(); }
    let chosen: ref<GenitalSource> = pool[BodyTweaksService.Draw(seed, 1103515245ul, ArraySize(pool))];
    if !IsDefined(chosen.m_token) { chosen.m_token = GameInstance.GetResourceDepot().LoadResource(chosen.m_path); }
    return chosen;
  }

  // The body mesh this man will have once ChangeBody is done, and the entry of the list it comes from, null for the game's own.
  private func BodyToCome(part: ref<entSkinnedMeshComponent>, seed: Uint64, out entry: ref<NewBody>) -> ResRef {
    let path: ResRef = ResourceAsyncRef.GetPath(part.mesh);
    let body: ref<NewBody> = this.BodyFor(false, seed);
    if !IsDefined(body) { return path; }
    // Another skin on the game's own shape.
    if body.IsSkin() {
      if body.IsLoaded() && NotEquals(body.Reskinned(path), path) { entry = body; }
      return path;
    }
    let skins: array<CName> = body.Skins();
    if !ArrayContains(skins, part.meshAppearance) && !ArrayContains(skins, BodyTweaksService.BaseTone(part.meshAppearance)) { return path; }
    entry = body;
    return body.m_meshes[0].m_path;
  }

  // The colour that comes closest to his hair, else to his beard or eyebrows. There are only five.
  private static func PubicColour(components: array<ref<IComponent>>) -> String {
    let kinds: array<String> = ["hh_", "hb_", "heb_"];
    for kind in kinds {
      for component in components {
        if StrBeginsWith(NameToString(component.GetName()), kind) {
          let colour: String = NameToString(BodyTweaksService.SkinOf(component));
          if StrBeginsWith(colour, "blonde") { return "blonde"; }
          if StrBeginsWith(colour, "ginger") || StrBeginsWith(colour, "red") { return "ginger"; }
          if StrBeginsWith(colour, "pink") { return "pink"; }
          if StrBeginsWith(colour, "green") || StrBeginsWith(colour, "goblin") { return "green"; }
          // Any other real colour is closest to black. "default" is only the shadow of the hair on the scalp.
          if NotEquals(colour, "default") && NotEquals(colour, "None") && NotEquals(colour, "") { return "black"; }
        }
      }
    }
    return "black";
  }

  // penis: the file of the model he got, or "none.mesh".
  private func PubicHair(body: ref<entSkinnedMeshComponent>, components: array<ref<IComponent>>, seed: Uint64, penis: String,
      out added: array<ref<IComponent>>, out dependencies: array<entVisualControllerDependency>) -> ref<entSkinnedMeshComponent> {
    let entry: ref<NewBody>;
    let path: ResRef = this.BodyToCome(body, seed, entry);
    let isHairy: Bool = IsDefined(entry) ? entry.m_isHairy : this.m_ownIsHairy;
    if !isHairy && (this.m_pubicMode == 0 || (this.m_pubicMode == 1 && BodyTweaksService.Draw(seed, 2654435761ul, 2) == 0)) { return null; }
    for fit in this.m_pubicFits {
      if Equals(fit.m_body, path) {
        let file: ResRef = ResRef.FromString(fit.m_start + penis);
        if !this.PubicToken(file).IsLoaded() { return null; }
        let shape: String = ArraySize(this.m_pubicShapes) == 0 ? "bush"
          : this.m_pubicShapes[BodyTweaksService.Draw(seed, 3266489917ul, ArraySize(this.m_pubicShapes))];
        BodyTweaksService.AddPart(body, file, 18446744073709551615ul, n"_mnbt_pubic", added, dependencies);
        let last: Int32 = ArraySize(added) - 1;
        let hair: ref<entSkinnedMeshComponent> = added[last] as entSkinnedMeshComponent;
        hair.meshAppearance = StringToName(shape + "_" + BodyTweaksService.PubicColour(components));
        dependencies[last].appearanceName = hair.meshAppearance;
        this.m_pubicAdded += 1;
        return hair;
      }
    }
    return null;
  }

  // Runs before the body is changed, so the new body takes over the mask and skin set here.
  private func ShowBody(builder: ref<EntityBuilderWrapper>, seed: Uint64, isBig: Bool) -> Void {
    let template: ref<EntityBuilderTemplateWrapper> = builder.GetTemplate();
    let components: array<ref<IComponent>> = BodyTweaksService.TemplateParts(template);
    let templateCount: Int32 = ArraySize(components);
    let appearance: ref<EntityBuilderAppearanceWrapper> = builder.GetAppearance();
    if IsDefined(appearance) {
      for component in appearance.GetComponents() { ArrayPush(components, component); }
    }

    let body: ref<entSkinnedMeshComponent>;
    let bodyIndex: Int32;
    let headSkin: CName;
    let look: CName = builder.GetAppearanceName();
    let hasUnknownArms: Bool = false;
    let hasGloves: Bool = false;
    let hasTrousers: Bool = false;
    let hasBoots: Bool = false;
    let hasLongTop: Bool = false;
    let hasHood: Bool = false;
    let hasHat: Bool = false;
    let i: Int32 = 0;
    while i < ArraySize(components) {
      let part: ref<entSkinnedMeshComponent> = components[i] as entSkinnedMeshComponent;
      if IsDefined(part) && !IsDefined(body)
        && (isBig ? BodyTweaksService.IsBigBody(part) : BodyTweaksService.IsBody(part)) {
        body = part;
        bodyIndex = i;
      } else {
        let name: String = NameToString(components[i].GetName());
        if BodyTweaksService.IsUnknownArm(components[i]) { hasUnknownArms = true; }
        if StrBeginsWith(name, "g1_") { hasGloves = true; }
        if StrBeginsWith(name, "t2_") && (StrContains(name, "hood") || StrContains(name, "strap_vest")) { hasHood = true; }
        if StrBeginsWith(name, "h1_") && !StrContains(name, "specs") && !StrContains(name, "cyberware") { hasHat = true; }
        if BodyTweaksService.IsLongTop(name) { hasLongTop = true; }
        if StrBeginsWith(name, "s1_") && StrContains(name, "boot") { hasBoots = true; }
        if StrBeginsWith(name, "l1_") || BodyTweaksService.IsLowered(name) { hasTrousers = true; }
        if StrBeginsWith(name, "h0_") {
          // Painted heads come in layers, the lowest one has the tone.
          if !BodyTweaksService.IsPlainTone(headSkin) { headSkin = BodyTweaksService.SkinOf(components[i]); }
        }
      }
      i += 1;
    }
    if this.m_clothing == 2 && !(isBig ? this.m_bigShorts : this.m_shorts).IsLoaded() { return; }
    if isBig && !IsDefined(body) {
      this.CountReason("big man with another kind of body", look);
      return;
    }
    // Without an overall there would be nothing left below the waist.
    if this.m_clothing == 1 && !hasTrousers {
      this.CountReason("topless: one-piece outfit or no trousers", look);
      return;
    }
    // Gloves stay on in topless mode; in the other modes they are hidden, so the hands are visible.
    let withHands: Bool = this.m_clothing != 1 || !hasGloves;
    let gaps: Int32 = BodyTweaksService.ArmGaps(components, IsDefined(body) ? body.chunkMask : 0ul, withHands);
    if hasUnknownArms || gaps < 0 {
      this.CountReason(hasUnknownArms ? "arms of a single character" : "one cyberarm, and nothing for the other side", look);
      return;
    }
    // The same parts of the body, at every detail level.
    let arms: Uint64 = 0ul;
    let torso: Uint64 = 60158916615ul;
    // Part 3, the hips: covered by the shorts, visible when naked.
    let hips: Uint64 = 8ul * 8594130945ul;
    let legs: Uint64 = 2122750343415ul;
    let ownArms: Uint64 = 15400682653440ul;
    if BodyTweaksService.Has(gaps, 1) { arms = arms | 2200097521920ul; }
    if BodyTweaksService.Has(gaps, 2) { arms = arms | 4400195043840ul; }
    if BodyTweaksService.Has(gaps, 4) { arms = arms | 8800390087680ul; }
    if IsDefined(body) && Equals(ResourceAsyncRef.GetPath(body.mesh), BodyTweaksService.BigBoxer()) {
      // Twelve parts per detail level. The factor repeats a mask at all four levels.
      arms = Cast<Uint64>(gaps) * 256ul * 68736258049ul;
      torso = 7ul * 68736258049ul;
      hips = 8ul * 68736258049ul;
      legs = 247ul * 68736258049ul;
      ownArms = 3840ul * 68736258049ul;
    }
    let isAdded: Bool = !IsDefined(body);
    if isAdded {
      if Equals(headSkin, n"") { return; }
      body = this.CreateBody(components, headSkin, look, bodyIndex);
      if !IsDefined(body) { return; }
    }

    // The game pairs some heads with a body of another tone, because clothes hide it. Tattoos, dirt and the like stay.
    let isPlainBody: Bool = BodyTweaksService.IsPlainTone(BodyTweaksService.BaseTone(body.meshAppearance));
    if isPlainBody && BodyTweaksService.IsPlainTone(headSkin) { body.meshAppearance = headSkin; }
    if Equals(body.meshAppearance, n"default") || Equals(body.meshAppearance, n"None") { body.meshAppearance = n"01_ca_pale"; }
    BodyTweaksService.ShowArms(components, body.meshAppearance, withHands);

    if this.m_range > 0 {
      this.ApplyRange();
      BodyTweaksService.ShowFromAfar(components);
      body.forcedLodDistance = entForcedLodDistance.Cinematic;
    }
    BodyTweaksService.DetachGarmentData(body);
    // Hoods and high collars cut into the head as well. Hats stay on, so their cuts stay, unless a hood made more.
    if hasHood || !hasHat {
      for component in components {
        if StrBeginsWith(NameToString(component.GetName()), "h0_") { BodyTweaksService.DetachGarmentData(component); }
      }
    }
    if this.m_clothing == 1 {
      for component in components {
        BodyTweaksService.HideTop(component);
        // A long shirt cuts the waistband away. With boots the data stays, it tucks the trouser legs in, but not after a
        // coat: that cuts everything down to the thighs.
        let name: String = NameToString(component.GetName());
        if (!hasBoots || hasLongTop) && (StrBeginsWith(name, "l1_") || BodyTweaksService.IsLowered(name)) { BodyTweaksService.DetachGarmentData(component); }
      }
      // Chest, neck and belly.
      body.chunkMask = body.chunkMask | torso | arms;
      this.m_shownCount += 1;
      if isAdded { this.InsertBody(body, components, bodyIndex < templateCount, template, appearance, seed); }
      return;
    }

    if this.m_clothing != 0 {
      for component in components { BodyTweaksService.HideClothes(component); }
      // Torso and legs. Part 3, the hips, stays covered while the shorts are on.
      body.chunkMask = (body.chunkMask & ownArms) | legs | arms;
      if this.m_clothing == 3 { body.chunkMask = body.chunkMask | hips; }
    }

    let added: array<ref<IComponent>>;
    let dependencies: array<entVisualControllerDependency>;

    if this.m_clothing == 2 {
      BodyTweaksService.AddPart(body, isBig ? BodyTweaksService.BigShorts() : BodyTweaksService.Shorts(), 18446744073709551615ul, n"_mnbt_shorts", added, dependencies);
      let shorts: ref<entSkinnedMeshComponent> = added[0] as entSkinnedMeshComponent;
      shorts.meshAppearance = n"black";
      dependencies[0].appearanceName = n"black";
      if bodyIndex < templateCount { template.AddComponent(shorts); } else { appearance.AddComponent(shorts); }
    }

    // Genitals on fully naked men only: under the shorts they would poke through. The models are made for the
    // average body, so big men keep their own build. The user chooses which models are erect and which are flaccid.
    if this.m_clothing == 3 && !isBig && !BodyTweaksService.IsSick(body.meshAppearance) {
      let penis: String = "none.mesh";
      let erect: Bool;
      // The meshes come in the plain skin tones, not in the special ones like tattoos or dirt.
      let tone: CName = BodyTweaksService.NearestTone(body.meshAppearance, headSkin);
      let source: ref<GenitalSource> = this.PickGenital(seed, tone, erect);
      if IsDefined(source) && IsDefined(source.m_token) && source.m_token.IsLoaded() {
        let before: Int32 = ArraySize(added);
        let shownParts: Uint64 = source.m_part > 0 ? Cast<Uint64>(source.m_part) : 18446744073709551615ul;
        BodyTweaksService.AddPart(body, source.m_path, shownParts, n"_mnbt_gens", added, dependencies);
        let genitals: ref<entSkinnedMeshComponent> = added[before] as entSkinnedMeshComponent;
        genitals.meshAppearance = tone;
        dependencies[before].appearanceName = genitals.meshAppearance;
        if bodyIndex < templateCount { template.AddComponent(genitals); } else { appearance.AddComponent(genitals); }
        this.m_genitalsAdded += 1;
        if erect { this.m_genitalsErect += 1; } else { this.m_genitalsFlaccid += 1; }
        penis = source.m_file;
      }
      let hair: ref<entSkinnedMeshComponent> = this.PubicHair(body, components, seed, penis, added, dependencies);
      if IsDefined(hair) {
        if bodyIndex < templateCount { template.AddComponent(hair); } else { appearance.AddComponent(hair); }
      }
    }

    BodyTweaksService.AddDependencies(components, dependencies);
    this.m_shownCount += 1;
    if isAdded { this.InsertBody(body, components, bodyIndex < templateCount, template, appearance, seed); }
  }

  private func InsertBody(body: ref<entSkinnedMeshComponent>, components: array<ref<IComponent>>, inTemplate: Bool,
      template: ref<EntityBuilderTemplateWrapper>, appearance: ref<EntityBuilderAppearanceWrapper>, seed: Uint64) -> Void {
    let added: array<ref<IComponent>>;
    let dependencies: array<entVisualControllerDependency>;
    BodyTweaksService.AddDependency(body, dependencies);
    if this.HasChoice(false) { this.ChangeBody(body, false, seed, added, dependencies); }
    ArrayPush(added, body);
    for component in added {
      if inTemplate { template.AddComponent(component); } else { appearance.AddComponent(component); }
    }
    BodyTweaksService.AddDependencies(components, dependencies);
    this.m_componentsAdded += ArraySize(added);
  }

  private static func SkinOf(component: ref<IComponent>) -> CName {
    let skinned: ref<entSkinnedMeshComponent> = component as entSkinnedMeshComponent;
    if IsDefined(skinned) { return skinned.meshAppearance; }
    let morph: ref<entMorphTargetSkinnedMeshComponent> = component as entMorphTargetSkinnedMeshComponent;
    if IsDefined(morph) { return morph.meshAppearance; }
    return n"";
  }

  private static func IsPlainTone(skin: CName) -> Bool {
    return Equals(skin, n"01_ca_pale") || Equals(skin, n"02_ca_limestone") || Equals(skin, n"03_ca_senna")
      || Equals(skin, n"04_ca_almond") || Equals(skin, n"05_bl_espresso") || Equals(skin, n"06_bl_dark");
  }

  // Sick skins have a small tanga painted on. A penis or pubic hair on top of it looks wrong.
  private static func IsSick(skin: CName) -> Bool { return StrContains(NameToString(skin), "_sick"); }

  // Reasons to leave a man alone completely. The others are only about his clothes.
  private static func IsWholeMan(reason: String) -> Bool {
    return StrBeginsWith(reason, "name of") || StrBeginsWith(reason, "excluded") || StrBeginsWith(reason, "another skeleton");
  }

  // Why this man still has the game's body. Goes through the same steps as ChangeBody.
  private func WhyKept(part: ref<entSkinnedMeshComponent>, seed: Uint64) -> String {
    let isBig: Bool = BodyTweaksService.IsBigBody(part);
    if !this.HasChoice(isBig) {
      return isBig ? "big man, and only the game's own is selected for big men" : "only the game's own is selected for average men";
    }
    let body: ref<NewBody> = this.BodyFor(isBig, seed);
    if !IsDefined(body) { return "the random mix chose the game's own body"; }
    if !body.IsLoaded() { return "the new body is still loading"; }
    if body.IsSkin() {
      let path: ResRef = ResourceAsyncRef.GetPath(part.mesh);
      if Equals(body.Reskinned(path), path) { return s"\(body.m_name) has no version for this body"; }
    } else {
      let skins: array<CName> = body.Skins();
      if !ArrayContains(skins, part.meshAppearance) && !ArrayContains(skins, BodyTweaksService.BaseTone(part.meshAppearance)) {
        return s"special skin \(NameToString(part.meshAppearance)), which \(body.m_name) does not have";
      }
    }
    return "he was there before the selection was changed";
  }

  // The facts worth showing first: look, record, the entry of the list he got (empty for the game's own), that entry's kind,
  // tone, original mesh, and why he was left alone. Empty if nobody is in the crosshair.
  public func Info(target: ref<GameObject>) -> array<String> {
    let out: array<String>;
    let puppet: ref<NPCPuppet> = target as NPCPuppet;
    if !IsDefined(puppet) { return out; }
    let name: String;
    let kind: String;
    let tone: String;
    let original: String;
    let kept: ref<entSkinnedMeshComponent>;
    let genital: Int32 = -1;
    let pubic: String;
    for component in puppet.GetComponents() {
      let part: ref<entSkinnedMeshComponent> = component as entSkinnedMeshComponent;
      if IsDefined(part) {
        let path: ResRef = ResourceAsyncRef.GetPath(part.mesh);
        if StrEndsWith(NameToString(part.name), "_mnbt_pubic") { pubic = NameToString(part.meshAppearance); }
        let model: Int32 = 0;
        while model < ArraySize(this.m_genitals) {
          let shownPart: Int32 = this.m_genitals[model].m_part;
          if Equals(this.m_genitals[model].m_path, path) && (shownPart == 0 || part.chunkMask == Cast<Uint64>(shownPart)) { genital = model; }
          model += 1;
        }
        for body in this.m_bodies {
          if !body.IsSkin() && Equals(body.m_meshes[0].m_path, path) {
            name = body.m_name;
            kind = "body";
            tone = NameToString(part.meshAppearance);
          }
          // Men with a new body may keep parts of the old one in another skin. The new body counts.
          if body.IsSkin() && NotEquals(kind, "body") && ArrayContains(body.m_to, path) {
            name = body.m_name;
            kind = "skin";
            tone = NameToString(part.meshAppearance);
            original = ResRef.ToString(body.m_from[ArrayFindFirst(body.m_to, path)]);
          }
        }
        if Equals(kind, "") && (BodyTweaksService.IsBody(part) || BodyTweaksService.IsBigBody(part)) {
          tone = NameToString(part.meshAppearance);
          original = ResRef.ToString(path);
          kept = part;
        }
      }
    }
    let reason: String;
    RWLock.Acquire(this.m_lock);
    let index: Int32 = ArrayFindFirst(this.m_reasonLooks, puppet.GetCurrentAppearanceName());
    if index >= 0 { reason = this.m_lookReasons[index]; }
    if Equals(kind, "") && IsDefined(kept) && !BodyTweaksService.IsWholeMan(reason) {
      let seed: Uint64 = BodyTweaksService.HashOf(puppet.GetEntityID()) + NameToHash(puppet.GetCurrentAppearanceName());
      reason = this.WhyKept(kept, seed) + (Equals(reason, "") ? "" : "; clothes: " + reason);
    }
    RWLock.Release(this.m_lock);
    ArrayPush(out, NameToString(puppet.GetCurrentAppearanceName()));
    ArrayPush(out, TDBID.ToStringDEBUG(puppet.GetRecordID()));
    ArrayPush(out, name);
    ArrayPush(out, kind);
    ArrayPush(out, tone);
    ArrayPush(out, original);
    ArrayPush(out, reason);
    // The number in the menu's list, -1 for none.
    ArrayPush(out, s"\(genital)");
    // Shape and colour, empty for none.
    ArrayPush(out, pubic);
    return out;
  }

  // For finding out why a man looks wrong.
  public func Describe(target: ref<GameObject>) -> String {
    let puppet: ref<NPCPuppet> = target as NPCPuppet;
    if !IsDefined(puppet) { return "nobody in the crosshair"; }
    let out: String = s"\(TDBID.ToStringDEBUG(puppet.GetRecordID())) \(NameToString(puppet.GetCurrentAppearanceName()))";
    RWLock.Acquire(this.m_lock);
    let index: Int32 = ArrayFindFirst(this.m_reasonLooks, puppet.GetCurrentAppearanceName());
    if index >= 0 { out += s", LEFT ALONE: \(this.m_lookReasons[index])"; }
    RWLock.Release(this.m_lock);
    for component in puppet.GetComponents() {
      let skin: String = NameToString(BodyTweaksService.SkinOf(component));
      let mask: Uint64 = 0ul;
      let skinned: ref<entSkinnedMeshComponent> = component as entSkinnedMeshComponent;
      if IsDefined(skinned) { mask = skinned.chunkMask; }
      let morph: ref<entMorphTargetSkinnedMeshComponent> = component as entMorphTargetSkinnedMeshComponent;
      if IsDefined(morph) { mask = morph.chunkMask; }
      let cloth: ref<entSkinnedClothComponent> = component as entSkinnedClothComponent;
      if IsDefined(cloth) { mask = cloth.chunkMask; }
      let rigid: ref<MeshComponent> = component as MeshComponent;
      if IsDefined(rigid) { mask = rigid.chunkMask; }
      if mask != 0ul { out += s", \(NameToString(component.GetName())): \(skin) (\(NameToString(component.GetClassName())) \(mask))"; }
    }
    return out;
  }

  // For every look the game stores which triangles of a mesh are hidden by the clothes above it, and how far others are
  // pushed in. That list belongs to a component ID and to the original mesh. On another mesh, or without the clothes,
  // it tears holes. A new ID leaves the list unused.
  private static func DetachGarmentData(component: ref<IComponent>) -> Void {
    component.id = CreateCRUID(NameToHash(StringToName(NameToString(component.name) + "_mnbt_free")));
  }

  // Only for the report: whether the list exists at this point and names the body. The lists are long, a sample is enough.
  private func CountGarmentData(builder: ref<EntityBuilderWrapper>) -> Void {
    if this.m_garmentData >= 200 { return; }
    let storage: ref<entEntityParametersStorage> = builder.GetEntityParams();
    if !IsDefined(storage) { return; }
    let ids: array<CRUID>;
    for parameter in storage.parameters {
      let garment: ref<entGarmentParameter> = parameter as entGarmentParameter;
      if IsDefined(garment) {
        this.m_garmentData += 1;
        for data in garment.componentsData { ArrayPush(ids, data.componentID); }
      }
    }
    let appearance: ref<EntityBuilderAppearanceWrapper> = builder.GetAppearance();
    if ArraySize(ids) == 0 || !IsDefined(appearance) { return; }
    for component in appearance.GetComponents() {
      let part: ref<entSkinnedMeshComponent> = component as entSkinnedMeshComponent;
      if IsDefined(part) && BodyTweaksService.IsBody(part) && ArrayContains(ids, part.id) { this.m_garmentDataForBody += 1; }
    }
  }

  // From afar the game shows one simple mesh per look, with the original clothes. This setting moves the switch further away.
  private static func ShowFromAfar(components: array<ref<IComponent>>) -> Void {
    for component in components {
      let controller: ref<entVisualControllerComponent> = component as entVisualControllerComponent;
      if IsDefined(controller) { controller.forcedLodDistance = entForcedLodDistance.Cinematic; }
      let part: ref<entSkinnedMeshComponent> = component as entSkinnedMeshComponent;
      if IsDefined(part) { part.forcedLodDistance = entForcedLodDistance.Cinematic; }
    }
  }

  private static func IsBody(part: ref<entSkinnedMeshComponent>) -> Bool {
    let path: ResRef = ResourceAsyncRef.GetPath(part.mesh);
    return Equals(path, BodyTweaksService.Average()) || Equals(path, BodyTweaksService.Muscular())
      || Equals(path, BodyTweaksService.Crowd()) || Equals(path, BodyTweaksService.CloseUp());
  }

  // One of the chosen entries. The same man always gets the same one. Null is the game's own body.
  private func BodyFor(isBig: Bool, seed: Uint64) -> ref<NewBody> {
    let chosen: array<ref<NewBody>>;
    if (isBig ? this.m_keepBig : this.m_keepAverage) { ArrayPush(chosen, null); }
    for body in this.m_bodies { if (isBig ? body.m_big : body.m_average) { ArrayPush(chosen, body); } }
    if ArraySize(chosen) == 0 { return null; }
    return chosen[Cast<Int32>(seed % Cast<Uint64>(ArraySize(chosen)))];
  }

  // Tops that reach below the hips, measured on the game's meshes: lowest point under 0.89 m.
  private static func IsLongTop(name: String) -> Bool {
    if !StrBeginsWith(name, "t1_") && !StrBeginsWith(name, "t2_") { return false; }
    return StrContains(name, "coat") || StrContains(name, "bathrobe") || StrContains(name, "dress") || StrContains(name, "evelyn")
      || StrContains(name, "psycho") || StrContains(name, "river") || StrContains(name, "asian") || StrContains(name, "apron")
      || StrContains(name, "takemura") || StrContains(name, "hood__homeless") || StrContains(name, "hood__loose")
      || StrContains(name, "cafeteria") || StrContains(name, "long_sides") || StrContains(name, "jacket__suit")
      || StrContains(name, "jacket__military") || StrContains(name, "tank__top") || StrContains(name, "tanktop")
      || StrContains(name, "chestband") || StrContains(name, "corset") || StrContains(name, "tshirt__large");
  }

  // Tops and jackets, and items worn over them. Jewellery and everything below the waist stays.
  private static func HideTop(component: ref<IComponent>) -> Void {
    let name: String = NameToString(component.GetName());
    let isItem: Bool = StrBeginsWith(name, "i1_") && !StrContains(name, "jewlery") && !StrContains(name, "neck")
      && !StrContains(name, "ring") && !StrContains(name, "wrist") && !StrContains(name, "chain");
    if BodyTweaksService.IsLowered(name) { return; }
    if StrBeginsWith(name, "t1_") || StrBeginsWith(name, "t2_") || isItem { BodyTweaksService.Hide(component); }
  }

  // Tops, jackets, trousers, shoes, gloves and items. Heads, hats, hair and cyberware stay.
  private static func HideClothes(component: ref<IComponent>) -> Void {
    let name: String = NameToString(component.GetName());
    if StrBeginsWith(name, "t1_") || StrBeginsWith(name, "t2_") || StrBeginsWith(name, "l1_")
      || StrBeginsWith(name, "s1_") || StrBeginsWith(name, "g1_") || StrBeginsWith(name, "i1_")
      || StrBeginsWith(name, "GarmentSkinnedMesh") { BodyTweaksService.Hide(component); }
  }

  private static func Hide(component: ref<IComponent>) -> Void {
    let skinned: ref<entSkinnedMeshComponent> = component as entSkinnedMeshComponent;
    if IsDefined(skinned) { skinned.chunkMask = 0ul; skinned.isEnabled = false; }
    let morph: ref<entMorphTargetSkinnedMeshComponent> = component as entMorphTargetSkinnedMeshComponent;
    if IsDefined(morph) { morph.chunkMask = 0ul; morph.isEnabled = false; }
    let cloth: ref<entSkinnedClothComponent> = component as entSkinnedClothComponent;
    if IsDefined(cloth) { cloth.chunkMask = 0ul; cloth.isEnabled = false; }
    let rigid: ref<MeshComponent> = component as MeshComponent;
    if IsDefined(rigid) { rigid.chunkMask = 0ul; rigid.isEnabled = false; }
  }

  private func ChangeBodies(components: array<ref<IComponent>>, isBig: Bool, seed: Uint64, out added: array<ref<IComponent>>,
      out dependencies: array<entVisualControllerDependency>) -> Void {
    for component in components {
      let part: ref<entSkinnedMeshComponent> = component as entSkinnedMeshComponent;
      if IsDefined(part) { this.ChangeBody(part, isBig, seed, added, dependencies); }
    }
  }

  private func ChangeBody(part: ref<entSkinnedMeshComponent>, isBig: Bool, seed: Uint64, out added: array<ref<IComponent>>,
      out dependencies: array<entVisualControllerDependency>) -> Void {
    let path: ResRef = ResourceAsyncRef.GetPath(part.mesh);
    if !(isBig ? BodyTweaksService.IsBigBody(part) : BodyTweaksService.IsBody(part)) { return; }

    let body: ref<NewBody> = this.BodyFor(isBig, seed);
    if !IsDefined(body) {
      this.CountMan(body, isBig);
      return;
    }
    // The same mesh with other textures: parts, skins and what clothes hide stay as they are.
    if body.IsSkin() {
      let reskinned: ResRef = body.Reskinned(path);
      if Equals(reskinned, path) { return; }
      if !body.IsLoaded() {
        this.m_notReady += 1;
        return;
      }
      part.mesh = ResourceAsyncRef.FromPath(reskinned);
      BodyTweaksService.AddDependency(part, dependencies);
      this.CountMan(body, isBig);
      return;
    }
    // New bodies are made for the average skeleton.
    if isBig { return; }

    let skins: array<CName> = body.Skins();
    if ArraySize(skins) == 0 {
      this.m_notReady += 1;
      return;
    }
    let tone: CName = BodyTweaksService.BaseTone(part.meshAppearance);
    if !ArrayContains(skins, part.meshAppearance) && ArrayContains(skins, tone) { part.meshAppearance = tone; }
    // Tattooed, dirty and synthetic skins do not exist on V's bodies. Those men keep their own body.
    if !ArrayContains(skins, part.meshAppearance) {
      let skin: String = NameToString(part.meshAppearance);
      if ArraySize(this.m_skippedSkins) < 100 && !ArrayContains(this.m_skippedSkins, skin) {
        ArrayPush(this.m_skippedSkins, skin);
      }
      return;
    }

    let mask: Uint64 = part.chunkMask;
    // Bits 0 to 10 are the parts in full detail. The simpler versions for distance follow, 11 parts each.
    let visible: Uint64 = mask & 2047ul;
    let kept: Uint64 = body.Kept(visible);
    if kept == visible { return; }
    // Parts of the original mesh keep its ID, so sleeves and collars still hide what is under them.
    if kept != 0ul {
      let originalId: CRUID = part.id;
      BodyTweaksService.AddPart(part, body.Reskinned(path), mask & (kept * 8594130945ul), n"_mnbt_kept", added, dependencies);
      added[ArraySize(added) - 1].id = originalId;
    }
    let i: Int32 = 1;
    while i < ArraySize(body.m_meshes) {
      let shown: Uint64 = body.m_meshes[i].Mask(visible);
      if shown != 0ul {
        BodyTweaksService.AddPart(part, body.m_meshes[i].m_path, shown, StringToName(s"_mnbt_\(i)"), added, dependencies);
      }
      i += 1;
    }

    part.mesh = ResourceAsyncRef.FromPath(body.m_meshes[0].m_path);
    part.chunkMask = body.m_meshes[0].Mask(visible);
    part.id = CreateCRUID(NameToHash(StringToName(NameToString(part.name) + "_mnbt_body")));
    BodyTweaksService.AddDependency(part, dependencies);
    this.CountMan(body, isBig);
  }

  // A second mesh that is attached to the skeleton in the same way as the body.
  private static func AddPart(body: ref<entSkinnedMeshComponent>, path: ResRef, mask: Uint64, suffix: CName,
      out added: array<ref<IComponent>>, out dependencies: array<entVisualControllerDependency>) -> Void {
    let part: ref<entSkinnedMeshComponent> = new entSkinnedMeshComponent();
    part.name = StringToName(NameToString(body.name) + NameToString(suffix));
    part.id = CreateCRUID(NameToHash(part.name));
    part.mesh = ResourceAsyncRef.FromPath(path);
    part.meshAppearance = body.meshAppearance;
    part.chunkMask = mask;
    part.isEnabled = body.isEnabled;
    part.isReplicable = body.isReplicable;
    part.localTransform = body.localTransform;
    part.parentTransform = body.parentTransform;
    part.skinning = body.skinning;
    part.useSkinningLOD = body.useSkinningLOD;
    part.boundingBoxLocalBoundsOverride = body.boundingBoxLocalBoundsOverride;
    part.renderSceneLayerMask = body.renderSceneLayerMask;
    part.autoHideDistance = body.autoHideDistance;
    part.forceLODLevel = body.forceLODLevel;
    part.castShadows = body.castShadows;
    part.castLocalShadows = body.castLocalShadows;
    part.acceptDismemberment = body.acceptDismemberment;
    part.renderingPlaneAnimationParam = body.renderingPlaneAnimationParam;
    part.visibilityAnimationParam = body.visibilityAnimationParam;
    part.order = body.order;
    part.LODMode = body.LODMode;
    part.useProxyMeshAsShadowMesh = body.useProxyMeshAsShadowMesh;
    part.forcedLodDistance = body.forcedLodDistance;
    part.version = body.version;
    ArrayPush(added, part);
    BodyTweaksService.AddDependency(part, dependencies);
  }

  private static func AddDependency(part: ref<entSkinnedMeshComponent>, out dependencies: array<entVisualControllerDependency>) -> Void {
    let dependency: entVisualControllerDependency;
    dependency.mesh = part.mesh;
    dependency.appearanceName = part.meshAppearance;
    dependency.componentName = part.name;
    ArrayPush(dependencies, dependency);
  }

  // The controller lists the meshes and skins to load for this look.
  private static func AddDependencies(components: array<ref<IComponent>>, dependencies: array<entVisualControllerDependency>) -> Void {
    for component in components {
      let controller: ref<entVisualControllerComponent> = component as entVisualControllerComponent;
      if IsDefined(controller) {
        let all: array<entVisualControllerDependency> = controller.appearanceDependency;
        for dependency in dependencies { ArrayPush(all, dependency); }
        controller.appearanceDependency = all;
      }
    }
  }

  public func Report() -> array<String> {
    let out: array<String>;
    ArrayPush(out, s"bodies and skins in the list: \(ArraySize(this.m_bodies)). Chosen, and men who got them since the last load:");
    if this.m_keepAverage { ArrayPush(out, s"  the game's own, for average men: \(this.m_keptAverageCount)"); }
    if this.m_keepBig { ArrayPush(out, s"  the game's own, for big men: \(this.m_keptBigCount)"); }
    for body in this.m_bodies {
      if body.m_average || body.m_big {
        ArrayPush(out, s"  \(body.m_name): \(body.m_averageCount + body.m_bigCount) (" + (body.m_average ? "average" : "") + (body.m_average && body.m_big ? " and " : "")
          + (body.m_big ? "big" : "") + (body.IsLoaded() ? ")" : ", not loaded)"));
      }
    }
    ArrayPush(out, s"clothing: \(this.m_clothing), clothes hidden so far on: \(this.m_shownCount); torso added: \(this.m_bodiesAdded); genitals added: \(this.m_genitalsAdded), erect: \(this.m_genitalsErect), flaccid: \(this.m_genitalsFlaccid)");
    ArrayPush(out, s"pubic hair mode: \(this.m_pubicMode), added: \(this.m_pubicAdded), files in use: \(ArraySize(this.m_pubicPaths))");
    ArrayPush(out, s"garment data found (first 200 NPCs): \(this.m_garmentData), naming their body: \(this.m_garmentDataForBody)");
    let table: ref<entDistanceLODsPresets> = this.Distances();
    ArrayPush(out, s"distance chosen: \(this.m_range), in the game's table: "
      + (IsDefined(table) ? FloatToString(table.definitions[2].cinematicDistanceLODs[3]) : "not found"));
    ArrayPush(out, s"components added: \(this.m_componentsAdded)");
    ArrayPush(out, s"left alone, meshes still loading: \(this.m_notReady)");
    ArrayPush(out, "left alone or dressed:");
    let i: Int32 = 0;
    while i < ArraySize(this.m_reasons) {
      ArrayPush(out, s"  \(this.m_reasonCounts[i]) \(this.m_reasons[i])");
      i += 1;
    }
    ArrayPush(out, "keep the game's body, skin missing on the new one:");
    for skin in this.m_skippedSkins { ArrayPush(out, "  " + skin); }
    return out;
  }
}
