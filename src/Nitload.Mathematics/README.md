# Nitload.Mathematics

Managed numeric and geometry types, including fixed-size vectors and matrices and arena-backed general matrices. General matrix storage is allocated explicitly. Operations such as `MatrixCompute.Add` take an output matrix supplied by the caller.

## Source layout

- [Numeric/Linear](Numeric/Linear) contains general matrix storage, matrix operations, and slicing by batch index.
- [Numeric/Runtime](Numeric/Runtime) contains SIMD contexts, dispatch, prediction, and worker code.
- [Numeric/Graphics](Numeric/Graphics) and [Geometries](Geometries) contain fixed-size graphics types and geometric primitives.

The public `float` addition path currently runs in managed code. The [runtime implementation diagram](../../doc/matrix/MatrixRuntime.svg) traces the parallel components and their current gaps. The [runtime design diagram](../../doc/matrix/MatrixRuntimeDesign.svg) describes the target flow and proposed custom-operator interfaces.

See [operator and native kernel coverage](../../doc/matrix/OperatorCoverage.md) for the BLAS and basic arithmetic checklist.
