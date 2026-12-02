module Records

type Shape =
    | Circle of radius: float
    | Rectangle of width: float * height: float

type Named =
    {
        Name: string
        Shape: Shape
    }

let area shape =
    match shape with
    | Circle radius -> System.Math.PI * radius * radius
    | Rectangle(width, height) -> width * height

let shapes =
    [
        {
            Name = "coin"
            Shape = Circle 1.2
        }
        {
            Name = "card"
            Shape = Rectangle(8.5, 5.4)
        }
    ]

for shape in shapes do
    printfn "%s has an area of %.2f" shape.Name (area shape.Shape)
