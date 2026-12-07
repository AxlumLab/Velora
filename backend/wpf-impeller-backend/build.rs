use std::env;
use std::path::{Path, PathBuf};

fn lib_filename(target_os: &str) -> &'static str {
    match target_os {
        "windows" => "impeller.dll",
        "macos" => "libimpeller.dylib",
        _ => "libimpeller.so",
    }
}

fn dir_contains_lib(dir: &Path, lib_name: &str) -> bool {
    dir.join(lib_name).is_file()
}

fn main() {
    println!("cargo:rerun-if-env-changed=IMPELLER_LIB_DIR");
    println!("cargo:rerun-if-changed=third_party/impeller");

    let target_os = env::var("CARGO_CFG_TARGET_OS").unwrap_or_else(|_| "linux".to_string());
    let target_arch = env::var("CARGO_CFG_TARGET_ARCH").unwrap_or_else(|_| "x86_64".to_string());
    let lib_name = lib_filename(&target_os);

    let mut candidates: Vec<PathBuf> = Vec::new();

    // 1. Environment variable IMPELLER_LIB_DIR
    if let Ok(env_dir) = env::var("IMPELLER_LIB_DIR") {
        let p = PathBuf::from(env_dir);
        if !p.as_os_str().is_empty() {
            candidates.push(p.join("lib"));
            candidates.push(p);
        }
    }

    // 2. Repo-relative third_party/impeller/<target-os>-<target-arch>/
    if let Ok(manifest_dir) = env::var("CARGO_MANIFEST_DIR") {
        let tp = Path::new(&manifest_dir).join("third_party").join("impeller");
        candidates.push(tp.join(format!("{target_os}-{target_arch}")));
        if target_arch == "x86_64" {
            candidates.push(tp.join(format!("{target_os}-x64")));
        } else if target_arch == "aarch64" {
            candidates.push(tp.join(format!("{target_os}-arm64")));
        }
    }

    // 3. System default dynamic library search directories
    if target_os != "windows" {
        candidates.push(PathBuf::from("/usr/lib"));
        candidates.push(PathBuf::from("/usr/local/lib"));
    }

    for dir in candidates {
        if dir_contains_lib(&dir, lib_name) {
            println!("cargo:rustc-link-search=native={}", dir.display());
            break;
        }
    }
}
