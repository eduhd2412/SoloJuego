// Solo Juego - dibujo con la tarjeta gráfica (Direct3D 11 + Direct2D).
// Direct3D 11 elige el nivel más alto que admita la PC: 12_1, 12_0, 11_1, 11_0, 10_1, 10_0 o 9_x.
#include <windows.h>
#include <d3d11.h>
#include <dxgi.h>
#include <d2d1_1.h>

#define API extern "C" __declspec(dllexport)

struct Contexto {
    ID3D11Device* d3d = nullptr;
    IDXGISwapChain* cadena = nullptr;
    ID2D1Factory1* fabrica = nullptr;
    ID2D1Device* dispositivo = nullptr;
    ID2D1DeviceContext* dc = nullptr;
    ID2D1Bitmap1* destino = nullptr;
    ID2D1SolidColorBrush* pincel = nullptr;
};

template <class T> static void Soltar(T*& p) { if (p) { p->Release(); p = nullptr; } }

API void __cdecl sj_destruir(Contexto* c)
{
    if (!c) return;
    if (c->dc) c->dc->SetTarget(nullptr);
    Soltar(c->pincel); Soltar(c->destino); Soltar(c->dc); Soltar(c->dispositivo);
    Soltar(c->fabrica); Soltar(c->cadena); Soltar(c->d3d);
    delete c;
}

static HRESULT CrearDestino(Contexto* c)
{
    IDXGISurface* superficie = nullptr;
    HRESULT h = c->cadena->GetBuffer(0, __uuidof(IDXGISurface), (void**)&superficie);
    if (FAILED(h)) return h;
    D2D1_BITMAP_PROPERTIES1 p = {};
    p.pixelFormat.format = DXGI_FORMAT_B8G8R8A8_UNORM;
    p.pixelFormat.alphaMode = D2D1_ALPHA_MODE_IGNORE;
    p.dpiX = p.dpiY = 96;
    p.bitmapOptions = D2D1_BITMAP_OPTIONS_TARGET | D2D1_BITMAP_OPTIONS_CANNOT_DRAW;
    h = c->dc->CreateBitmapFromDxgiSurface(superficie, &p, &c->destino);
    superficie->Release();
    if (FAILED(h)) return h;
    c->dc->SetTarget(c->destino);
    c->dc->SetDpi(96, 96);
    return S_OK;
}

static HRESULT Preparar(Contexto* c, HWND ventana, int ancho, int alto, int* nivel)
{
    static const D3D_FEATURE_LEVEL niveles[] = {
        (D3D_FEATURE_LEVEL)0xc100, (D3D_FEATURE_LEVEL)0xc000, D3D_FEATURE_LEVEL_11_1, D3D_FEATURE_LEVEL_11_0,
        D3D_FEATURE_LEVEL_10_1, D3D_FEATURE_LEVEL_10_0, D3D_FEATURE_LEVEL_9_3, D3D_FEATURE_LEVEL_9_2, D3D_FEATURE_LEVEL_9_1 };
    DXGI_SWAP_CHAIN_DESC d = {};
    d.BufferDesc.Width = ancho;
    d.BufferDesc.Height = alto;
    d.BufferDesc.Format = DXGI_FORMAT_B8G8R8A8_UNORM;
    d.SampleDesc.Count = 1;
    d.BufferUsage = DXGI_USAGE_RENDER_TARGET_OUTPUT;
    d.BufferCount = 1;
    d.OutputWindow = ventana;
    d.Windowed = TRUE;
    d.SwapEffect = DXGI_SWAP_EFFECT_DISCARD;

    D3D_FEATURE_LEVEL elegido = D3D_FEATURE_LEVEL_9_1;
    HRESULT h = E_FAIL;
    // Los Windows que no conocen 12_x rechazan la lista completa: se reintenta sin esos niveles.
    for (int salto = 0; salto <= 3; salto++) {
        if (salto == 1) continue;
        h = D3D11CreateDeviceAndSwapChain(nullptr, D3D_DRIVER_TYPE_HARDWARE, nullptr, D3D11_CREATE_DEVICE_BGRA_SUPPORT,
            niveles + salto, ARRAYSIZE(niveles) - salto, D3D11_SDK_VERSION, &d, &c->cadena, &c->d3d, &elegido, nullptr);
        if (h != E_INVALIDARG) break;
    }
    if (FAILED(h)) return h;
    *nivel = (int)elegido;

    h = D2D1CreateFactory(D2D1_FACTORY_TYPE_SINGLE_THREADED, __uuidof(ID2D1Factory1), nullptr, (void**)&c->fabrica);
    if (FAILED(h)) return h;
    IDXGIDevice* dxgi = nullptr;
    h = c->d3d->QueryInterface(__uuidof(IDXGIDevice), (void**)&dxgi);
    if (FAILED(h)) return h;
    h = c->fabrica->CreateDevice(dxgi, &c->dispositivo);
    dxgi->Release();
    if (FAILED(h)) return h;
    h = c->dispositivo->CreateDeviceContext(D2D1_DEVICE_CONTEXT_OPTIONS_NONE, &c->dc);
    if (FAILED(h)) return h;

    h = CrearDestino(c);
    if (FAILED(h)) return h;
    D2D1_COLOR_F blanco = { 1, 1, 1, 1 };
    return c->dc->CreateSolidColorBrush(blanco, &c->pincel);
}

API Contexto* __cdecl sj_crear(HWND ventana, int ancho, int alto, int* nivel)
{
    Contexto* c = new Contexto();
    if (FAILED(Preparar(c, ventana, ancho, alto, nivel))) { sj_destruir(c); return nullptr; }
    return c;
}

// La ventana cambió de tamaño: la imagen debe medir lo mismo para que no se estire ni se corte.
API int __cdecl sj_tamano(Contexto* c, int ancho, int alto)
{
    c->dc->SetTarget(nullptr);
    Soltar(c->destino);
    if (FAILED(c->cadena->ResizeBuffers(0, ancho, alto, DXGI_FORMAT_UNKNOWN, 0))) return -1;
    return FAILED(CrearDestino(c)) ? -1 : 0;
}

// Pixeles BGRA con alfa premultiplicado (Format32bppPArgb en .NET).
API ID2D1Bitmap* __cdecl sj_imagen(Contexto* c, const void* pixeles, int ancho, int alto, int paso)
{
    D2D1_BITMAP_PROPERTIES p = {};
    p.pixelFormat.format = DXGI_FORMAT_B8G8R8A8_UNORM;
    p.pixelFormat.alphaMode = D2D1_ALPHA_MODE_PREMULTIPLIED;
    p.dpiX = p.dpiY = 96;
    D2D1_SIZE_U t = { (UINT32)ancho, (UINT32)alto };
    ID2D1Bitmap* b = nullptr;
    ID2D1RenderTarget* r = c->dc;
    if (FAILED(r->CreateBitmap(t, pixeles, (UINT32)paso, &p, &b))) return nullptr;
    return b;
}

API void __cdecl sj_soltar(ID2D1Bitmap* b) { if (b) b->Release(); }

API void __cdecl sj_empezar(Contexto* c)
{
    c->dc->BeginDraw();
    ID2D1RenderTarget* r = c->dc;
    D2D1_COLOR_F negro = { 0, 0, 0, 1 };
    r->Clear(&negro);
}

API void __cdecl sj_dibujar(Contexto* c, ID2D1Bitmap* b, float x, float y, float ancho, float alto, float opacidad, float grados)
{
    if (!b) return;
    ID2D1RenderTarget* r = c->dc;
    D2D1_MATRIX_3X2_F igual = {};
    igual._11 = igual._22 = 1;
    if (grados != 0) {
        D2D1_MATRIX_3X2_F giro;
        D2D1_POINT_2F centro = { x + ancho / 2, y + alto / 2 };
        D2D1MakeRotateMatrix(grados, centro, &giro);
        r->SetTransform(&giro);
    }
    D2D1_RECT_F donde = { x, y, x + ancho, y + alto };
    r->DrawBitmap(b, &donde, opacidad, D2D1_BITMAP_INTERPOLATION_MODE_LINEAR, nullptr);
    if (grados != 0) r->SetTransform(&igual);
}

static void Color(Contexto* c, unsigned int argb)
{
    D2D1_COLOR_F k = { ((argb >> 16) & 255) / 255.f, ((argb >> 8) & 255) / 255.f, (argb & 255) / 255.f, (argb >> 24) / 255.f };
    c->pincel->SetColor(&k);
}

API void __cdecl sj_linea(Contexto* c, float x1, float y1, float x2, float y2, unsigned int argb, float grosor)
{
    Color(c, argb);
    D2D1_POINT_2F a = { x1, y1 }, b = { x2, y2 };
    ID2D1RenderTarget* r = c->dc;
    r->DrawLine(a, b, c->pincel, grosor, nullptr);
}

API void __cdecl sj_rect(Contexto* c, float x, float y, float ancho, float alto, unsigned int argb)
{
    Color(c, argb);
    D2D1_RECT_F q = { x, y, x + ancho, y + alto };
    ID2D1RenderTarget* r = c->dc;
    r->FillRectangle(&q, c->pincel);
}

// 0 = bien, 1 = ventana tapada, negativo = hay que abandonar DirectX.
API int __cdecl sj_terminar(Contexto* c)
{
    if (FAILED(c->dc->EndDraw())) return -1;
    HRESULT h = c->cadena->Present(1, 0);
    if (h == DXGI_STATUS_OCCLUDED) return 1;
    return FAILED(h) ? -2 : 0;
}
