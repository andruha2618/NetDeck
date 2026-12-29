# Windows UI verification only

This branch intentionally contains only managed application sources, images, fonts and regression fixtures. It does not contain NativeAuth, NativeRuntime, Apple components or a complete distributable. Its workflow validates actual WPF startup, responsive layout and core logic. Full device/Apple ID runtime remains in the separate local project. No production release is created.
