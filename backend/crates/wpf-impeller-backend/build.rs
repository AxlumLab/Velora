use std::env;
use std::path::{Path, PathBuf};

fn main() {
    println!("cargo:rustc-check-cfg=cfg(velora_static_impeller)");
    println!("cargo:rerun-if-env-changed=IMPELLER_STATIC_LIB_DIR");

    let target_os = env::var("CARGO_CFG_TARGET_OS").unwrap();
    let target_arch = env::var("CARGO_CFG_TARGET_ARCH").unwrap();
    let archive_name = if target_os == "windows" {
        "impeller.lib"
    } else {
        "libimpeller.a"
    };

    let explicit_dir = env::var_os("IMPELLER_STATIC_LIB_DIR").map(PathBuf::from);
    let vendor_dir = Path::new("third_party/impeller").join(format!("{target_os}-{target_arch}"));
    let root = explicit_dir.as_deref().unwrap_or(&vendor_dir);
    let candidates = [root.join(archive_name), root.join("lib").join(archive_name)];
    for candidate in &candidates {
        println!("cargo:rerun-if-changed={}", candidate.display());
    }

    let Some(archive) = candidates.iter().find(|candidate| candidate.is_file()) else {
        if explicit_dir.is_some() {
            panic!(
                "Missing Impeller static archive {archive_name} under {}",
                root.display()
            );
        }
        return;
    };

    let archive = archive
        .canonicalize()
        .expect("resolve Impeller static archive");
    println!("cargo:rustc-cfg=velora_static_impeller");
    println!(
        "cargo:rustc-link-search=native={}",
        archive.parent().unwrap().display()
    );
    println!("cargo:rustc-link-lib=static:-bundle=impeller");

    if target_os == "macos" {
        println!("cargo:rustc-link-lib=c++");
        for framework in [
            "AppKit",
            "CoreFoundation",
            "CoreGraphics",
            "CoreText",
            "Metal",
            "QuartzCore",
        ] {
            println!("cargo:rustc-link-lib=framework={framework}");
        }
    }
}
