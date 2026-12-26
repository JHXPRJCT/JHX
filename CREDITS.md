## Credits / Katkılar

- **Kelvaroq** — JHX ports the host RAM safeguard from build **0091** in `host.rs` and the **0091/0099** check in `shadow.rs`. When available physical RAM is low, the latter keeps the copy in host memory instead of creating a new GPU copy.
- **fablinoo** — Thank you for your contributions to the build community. Katkıların için teşekkürler.
- **Marvisak and the VIctory contributors**, **CNF, LarpCity and the larp contributors**, **CoinTosser (Hustler)** and **codyrainy-bit and the LarpCeption contributors** — upstream engine work, including the LarpCeption shadow atlas changes.
- **FiveNine and the TrueKeys contributors** — keyboard and mouse support. **TrustNo1 and the Darner contributors** — TrueKeys integration and Windows compatibility work.
- **VODKA contributors** — **rison1337** for the shoreline fix and **VGLALALA** and **Vados2343** for RDNA2 work documented by Darner.
- **Atlas Package Contributors** — Includes Atlas Package (Atlas, Mid-Layer, Loom) — GPL-3.0-or-later

### Additional projects and contributors / Diğer projeler ve katkılar

- **Kelvaroq and VIrage** — BuildWatch benchmark data. The code ports above are separate from this data credit.
- **Skodar and larp-more-better** — Streamline motion scale convention and issue #53. **apex-compute** — ANR FG. **dashdogy** — MFG Unlocker.
- **seven** — Homestead. **ClearW0lf** — TrueKeys bindings editor. **Kenney**, **DejaVu** and the other asset authors listed in the TrueKeys notices — interface assets and fonts. Cover artwork © Rockstar Games.
- **Frontier** and **SHADDER** — see the respective licenses in the source notices.
- The Atlas authors also acknowledge **DropItLikeItsHot (DILIH)**, **cafe (Darner)**, **skuza-oss/vodka**, **dsvk/bandaid**, **jaylikesbunda/VIKit** and **ItsNotRexed/Leonida** for upstream work and references.
- Additional contributors acknowledged by the Darner and VODKA projects include **subbon**, **shiroaki193**, **SousaTrashBin**, **iceboerg00**, **ka1qux**, **Strykus**, **twinsticks**, **iws322112**, **lanjak**, **lucasreis1**, **m0rsec**, **HungrySharkNet**, **grosterr**, **relaymlg**, **Benson5650**, **davetheshrew** and **Baphomet**. These are upstream acknowledgments. Individual changes may differ between builds.

### Sources / Kaynaklar

- Kelvaroq ports in JHX 1.3.9 — [host.rs](https://github.com/JHXPRJCT/JHX/blob/v1.3.9/engine/crates/larp-gpu/src/host.rs#L881) and [shadow.rs](https://github.com/JHXPRJCT/JHX/blob/v1.3.9/engine/crates/larp-gpu/src/shadow.rs#L315)
- [larp](https://github.com/larpcity/larp) · [LarpCeption shadow changes](https://github.com/codyrainy-bit/LarpCeption/commit/b129ecc08dbd9b2144cc08209f8761cdb2716768) · [Darner RDNA2 changes](https://git.gtahub.st/TrustNo1/Darner/commit/667a533fe40cbfe58bba985f5997c2face85bf8c)
- [Licenses, project notices and image sources on GitHub](https://github.com/JHXPRJCT/JHX/tree/v1.3.9/notices) · [GTAHub](https://git.gtahub.st/jhxproject/JHX/src/tag/v1.3.9/notices)
