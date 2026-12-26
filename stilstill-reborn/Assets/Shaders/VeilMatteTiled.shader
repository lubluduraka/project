Shader "Stilstill/VeilMatteTiled"
{
    Properties
    {
        _MainTex ("Фактура", 2D) = "white" {}
        _Color ("Цвет", Color) = (1,1,1,1)
        _Tiles ("Повторов на метр (0 = UV модели)", Float) = 0
        _PatternContrast ("Pattern contrast", Range(0,1)) = 1
        _SoilBlend ("Soil softening", Range(0,1)) = 0
        _Relief ("Рельеф", Range(0,0.12)) = 0
        _Sheen ("Блеск", Range(0,1)) = 0
        _Rain ("Маска воды", Range(0,1)) = 0
        _Track ("Гравий", 2D) = "white" {}
        _SquareLamps ("Фонари площади XZ", Vector) = (0,0,0,0)
        _FarLamps ("Дальние фонари XZ", Vector) = (0,0,0,0)
        _CentreLamp ("Фонарь клумбы XZ", Vector) = (0,0,0,0)
        _Verge ("Обочина", 2D) = "white" {}
        _Weathering ("Потёртости остановки", Range(0,1)) = 0
        _Flow ("Скорость течения", Range(0,1)) = 0
        _Glow ("Самосвечение", Range(0,1.5)) = 0
    }
    // Per-metre UVs use object scale and local normals, so keep those transforms.
    SubShader
    {
        Tags { "RenderType"="Opaque" "DisableBatching"="True" }
        UsePass "Stilstill/VeilMatte/BASE"
        UsePass "Stilstill/VeilMatte/ADD"
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
}
