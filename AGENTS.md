# ClubHub Quest

- This fork targets standalone Meta Quest. Wait for the user to request a Quest APK build. Browser builds use the original ClubHub project.

- Use incremental Unity builds in the existing project. Preserve Library, Bee, Gradle and platform build caches. Avoid clean builds and cache deletion unless explicitly requested. Unity may rebuild inputs whose fingerprints changed.
