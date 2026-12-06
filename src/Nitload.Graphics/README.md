# Nitload.Graphics

Managed OpenGL bindings and rendering infrastructure. The project includes GLFW interop, render streams, view surfaces, image handling, and shader helpers. It uses [Nitload.Common](../Nitload.Common/README.md), [Nitload.Mathematics](../Nitload.Mathematics/README.md), and the [native runtime](../Nitload.Native/README.md).

## Working on OpenGL

- [OpenGL](OpenGL) contains the handwritten runtime and shader code.
- [OpenGL/Generated](OpenGL/Generated) contains the generated bindings. Use [Nitload.GenerateGL](../../tools/Nitload.GenerateGL/README.md) to regenerate them.
