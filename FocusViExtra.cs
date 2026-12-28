// Focus VI Mod Loader 1.6.12 - internacionalizacion (es/en/pt/fr/zh),
// banderitas de idioma, punto de mapa addon y selector de runner.
// C# viejo compatible con csc .NET Framework: sin sintaxis moderna,
// interpolacion ni funciones locales.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using ClancyModConverter;

namespace FocusVI
{
 // Textos fuente en espanol (rioplatense). T(es) devuelve la traduccion al
 // idioma activo; si no hay traduccion, devuelve el espanol tal cual.
 // Apply(root) traduce los Text de los controles guardando el original
 // espanol en AccessibleDescription="focusvi-es:...", asi cambiar de idioma
 // de nuevo vuelve a traducir desde el espanol y no desde la traduccion.
 // Controles con AccessibleDescription="__notranslate__" no se tocan
 // (nombres de mods, rutas, nombres de idioma). TextBox/ListBox/ComboBox
 // tampoco: su texto es del usuario. AccessibleName NO se pisa: los botones
 // de navegacion/modo lo usan como texto espanol y su Paint ya hace
 // I18n.T(AccessibleName). ChipPanel.Caption se traduce solo si Logo==null
 // (los chips con logo no muestran Caption y su AccessibleName es el juego).
 static class I18n
 {
  static string lang = "es";
  static bool chosen = false;
  static bool suppressPicker = false;
  static Dictionary<string,string> dictEn = null;
  static Dictionary<string,string> dictPt = null;
  static Dictionary<string,string> dictFr = null;
  static Dictionary<string,string> dictZh = null;

  static I18n()
  {
   try
   {
    string path = LanguagePath();
    if (File.Exists(path))
    {
     string code = File.ReadAllText(path).Trim().ToLower();
     if (Valid(code)) { lang = code; chosen = true; }
    }
   }
   catch { }
  }

  static string LanguagePath()
  {
   return Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
    "FocusVIModLoader", "language.txt");
  }

  static bool Valid(string code)
  {
   return code == "es" || code == "en" || code == "pt" || code == "fr" || code == "zh";
  }

  public static string Lang { get { return lang; } }
  // Habia un idioma guardado valido al arrancar.
  public static bool Chosen { get { return chosen; } }
  // Para tests: no mostrar el selector de idioma de primera vez.
  public static bool SuppressPicker
  {
   get { return suppressPicker; }
   set { suppressPicker = value; }
  }

  public static void Set(string code, bool persist)
  {
   if (code == null) return;
   code = code.Trim().ToLower();
   if (!Valid(code)) return;
   lang = code;
   if (persist)
   {
    chosen = true;
    try
    {
     string path = LanguagePath();
     Directory.CreateDirectory(Path.GetDirectoryName(path));
     File.WriteAllText(path, code);
    }
    catch { }
   }
  }

  static void Ensure()
  {
   if (dictEn != null) return;
   dictEn = new Dictionary<string,string>();
   dictPt = new Dictionary<string,string>();
   dictFr = new Dictionary<string,string>();
   dictZh = new Dictionary<string,string>();
   Add("Inicio", "Home", "Início", "Accueil", "主页");
   Add("Mods instalados", "Installed mods", "Mods instalados", "Mods installés", "已安装模组");
   Add("Ayuda", "Help", "Ajuda", "Aide", "帮助");
   Add("Acerca de", "About", "Sobre", "À propos", "关于");
   Add("R U N N E R   E N   U S O", "R U N N E R   I N   U S E", "R U N N E R   E M   U S O", "R U N N E R   U T I L I S É", "正 在 使 用 的 运 行 器");
   Add("Cambiar ruta", "Change path", "Alterar caminho", "Changer le chemin", "更改路径");
   Add("Sin runner elegido", "No runner selected", "Nenhum runner selecionado", "Aucun runner choisi", "未选择运行器");
   Add("Sin trainer detectado", "No trainer detected", "Nenhum trainer detectado", "Aucun trainer détecté", "未检测到修改器");
   Add("Loader loose: listo", "Loose loader: ready", "Loader loose: pronto", "Loader loose : prêt", "Loose 加载器：就绪");
   Add("Loader loose: falta", "Loose loader: missing", "Loader loose: falta", "Loader loose : manquant", "Loose 加载器：缺失");
   Add("Idioma", "Language", "Idioma", "Langue", "语言");
   Add("Cerrar", "Close", "Fechar", "Fermer", "关闭");
   Add("Elegí tu idioma", "Choose your language", "Escolha seu idioma", "Choisissez votre langue", "选择你的语言");
   Add("Podés cambiarlo cuando quieras desde la banderita de la barra lateral.", "You can change it anytime from the little flag in the sidebar.", "Você pode alterá-lo quando quiser pela bandeirinha da barra lateral.", "Vous pouvez la changer à tout moment depuis le petit drapeau de la barre latérale.", "你可以随时通过侧边栏的小旗帜更改语言。");
   Add("P R I M E R A   V E Z", "F I R S T   T I M E", "P R I M E I R A   V E Z", "P R E M I È R E   F O I S", "首 次 使 用");
   Add("Cancelar", "Cancel", "Cancelar", "Annuler", "取消");
   Add("Ropa: diseñá para Jason o Lucía con plantilla PNG, o arrastrá un ped (ydd/zip).", "Clothing: design for Jason or Lucia with a PNG template, or drag a ped (ydd/zip).", "Roupas: desenhe para Jason ou Lucia com modelo PNG, ou arraste um ped (ydd/zip).", "Vêtements : créez pour Jason ou Lucia avec un modèle PNG, ou glissez un ped (ydd/zip).", "服装：用 PNG 模板为 Jason 或 Lucia 设计，或拖入 ped（ydd/zip）。");
   Add("Exportá la plantilla, editala con IA o a mano y volvé a importarla.", "Export the template, edit it with AI or by hand, then import it back.", "Exporte o modelo, edite com IA ou à mão e importe de volta.", "Exportez le modèle, modifiez-le avec l'IA ou à la main, puis réimportez-le.", "导出模板，用 AI 或手动编辑后再导入。");
   Add("Personaje y prenda", "Character and garment", "Personagem e peça", "Personnage et vêtement", "角色与服装");
   Add("Diseño propio como addon", "Your own design as an addon", "Desenho próprio como addon", "Votre design en addon", "你的设计作为 addon");
   Add("Instalando en", "Installing in", "Instalando em", "Installation dans", "正在安装到");
   Add("No cierres la ventana", "Do not close the window", "Não feche a janela", "Ne fermez pas la fenêtre", "请勿关闭窗口");
   Add("Preparando el garage…", "Preparing the garage…", "Preparando a garagem…", "Préparation du garage…", "正在准备车库…");
   Add("Buscando las herramientas…", "Looking for the tools…", "Procurando as ferramentas…", "Recherche des outils…", "正在找工具…");
   Add("Abriendo el portón…", "Opening the garage door…", "Abrindo o portão…", "Ouverture de la porte du garage…", "正在打开车库门…");
   Add("Lustrando la carrocería…", "Polishing the bodywork…", "Lustrando a carroceria…", "Polissage de la carrosserie…", "正在擦亮车身…");
   Add("Ajustando las puertas…", "Adjusting the doors…", "Ajustando as portas…", "Réglage des portes…", "正在调整车门…");
   Add("Inflando las ruedas…", "Inflating the tires…", "Enchendo os pneus…", "Gonflage des pneus…", "正在给轮胎充气…");
   Add("Puliendo los faros…", "Polishing the headlights…", "Polindo os faróis…", "Polissage des phares…", "正在擦亮车灯…");
   Add("Guardándolo en el garage…", "Parking it in the garage…", "Guardando na garagem…", "Rangement dans le garage…", "正在停进车库…");
   Add("Buscando las llaves…", "Looking for the keys…", "Procurando as chaves…", "Recherche des clés…", "正在找钥匙…");
   Add("Acomodando el espejo…", "Adjusting the mirror…", "Ajustando o espelho…", "Réglage du rétroviseur…", "正在调整后视镜…");
   Add("Dejándolo listo para salir…", "Getting it ready to go out…", "Deixando pronto para sair…", "Préparation pour la sortie…", "正在准备出发…");
   Add("Revisando que arranque…", "Checking that it starts…", "Verificando se liga…", "Vérification du démarrage…", "正在检查能否启动…");
   Add("Mirando las ruedas…", "Checking the wheels…", "Olhando as rodas…", "Contrôle des roues…", "正在检查车轮…");
   Add("Último vistazo al garage…", "One last look at the garage…", "Última olhada na garagem…", "Dernier coup d'œil au garage…", "最后看一眼车库…");
   Add("Buscando la prenda…", "Looking for the garment…", "Procurando a peça…", "Recherche du vêtement…", "正在找衣服…");
   Add("Eligiendo la tela…", "Choosing the fabric…", "Escolhendo o tecido…", "Choix du tissu…", "正在挑选布料…");
   Add("Preparando el probador…", "Preparing the fitting room…", "Preparando o provador…", "Préparation de la cabine d'essayage…", "正在准备试衣间…");
   Add("Cortando la tela…", "Cutting the fabric…", "Cortando o tecido…", "Coupe du tissu…", "正在裁剪布料…");
   Add("Cosiento los bordes…", "Sewing the edges…", "Costurando as bordas…", "Couture des bords…", "正在缝边…");
   Add("Probando el calce…", "Trying the fit…", "Provando o caimento…", "Essayage de la coupe…", "正在试穿合身度…");
   Add("Planchando la prenda…", "Ironing the garment…", "Passando a peça…", "Repassage du vêtement…", "正在熨衣服…");
   Add("Colgándola en el armario…", "Hanging it in the wardrobe…", "Pendurando no armário…", "Accrochage dans l'armoire…", "正在挂进衣柜…");
   Add("Acomodando el perchero…", "Tidying the clothes rack…", "Arrumando a arara…", "Rangement du portant…", "正在整理衣架…");
   Add("Guardándola con cuidado…", "Putting it away carefully…", "Guardando com cuidado…", "Rangement avec soin…", "正在小心收好…");
   Add("Revisando las costuras…", "Checking the seams…", "Revisando as costuras…", "Contrôle des coutures…", "正在检查缝线…");
   Add("Mirando cómo queda puesto…", "Seeing how it looks on…", "Vendo como fica no corpo…", "Regard sur le rendu porté…", "正在看上身效果…");
   Add("Último vistazo al espejo…", "One last look in the mirror…", "Última olhada no espelho…", "Dernier coup d'œil dans le miroir…", "最后照一下镜子…");
   Add("Buscando el vinilo…", "Looking for the vinyl…", "Procurando o vinil…", "Recherche du vinyle…", "正在找贴纸…");
   Add("Limpiando el vidrio…", "Cleaning the glass…", "Limpando o vidro…", "Nettoyage de la vitre…", "正在擦玻璃…");
   Add("Preparando la espátula…", "Preparing the squeegee…", "Preparando a espátula…", "Préparation de la raclette…", "正在准备刮板…");
   Add("Recortando el vinilo…", "Trimming the vinyl…", "Recortando o vinil…", "Découpe du vinyle…", "正在裁剪贴纸…");
   Add("Preparando el adhesivo…", "Preparing the adhesive…", "Preparando o adesivo…", "Préparation de l'adhésif…", "正在准备胶水…");
   Add("Midiendo el vidrio…", "Measuring the glass…", "Medindo o vidro…", "Mesure de la vitre…", "正在测量玻璃…");
   Add("Acomodando el vinilo…", "Positioning the vinyl…", "Acomodando o vinil…", "Positionnement du vinyle…", "正在摆正贴纸…");
   Add("Pegándolo despacito…", "Sticking it on slowly…", "Colando devagarinho…", "Collage en douceur…", "正在慢慢贴上…");
   Add("Pasando la espátula…", "Smoothing with the squeegee…", "Passando a espátula…", "Passage de la raclette…", "正在用刮板抚平…");
   Add("Sacando las burbujas…", "Removing the bubbles…", "Tirando as bolhas…", "Chasse aux bulles…", "正在去除气泡…");
   Add("Mirando si quedó derecho…", "Checking if it is straight…", "Vendo se ficou reto…", "Vérification de l'alignement…", "正在检查是否贴正…");
   Add("Revisando las burbujas…", "Checking for bubbles…", "Revisando as bolhas…", "Contrôle des bulles…", "正在检查气泡…");
   Add("Último vistazo al vidrio…", "One last look at the glass…", "Última olhada no vidro…", "Dernier coup d'œil à la vitre…", "最后看一眼玻璃…");
   Add("Buscando el lugar…", "Looking for the place…", "Procurando o lugar…", "Recherche du lieu…", "正在寻找地点…");
   Add("Abriendo el mapa…", "Opening the map…", "Abrindo o mapa…", "Ouverture de la carte…", "正在打开地图…");
   Add("Preparando el terreno…", "Preparing the ground…", "Preparando o terreno…", "Préparation du terrain…", "正在准备场地…");
   Add("Dibujando el plano…", "Drawing the plan…", "Desenhando a planta…", "Dessin du plan…", "正在绘制平面图…");
   Add("Marcando el terreno…", "Marking the ground…", "Marcando o terreno…", "Marquage du terrain…", "正在标记场地…");
   Add("Midiendo la esquina…", "Measuring the corner…", "Medindo a esquina…", "Mesure du coin…", "正在测量街角…");
   Add("Levantando las paredes…", "Raising the walls…", "Levantando as paredes…", "Élévation des murs…", "正在砌墙…");
   Add("Plantando los árboles…", "Planting the trees…", "Plantando as árvores…", "Plantation des arbres…", "正在种树…");
   Add("Pintando las calles…", "Painting the streets…", "Pintando as ruas…", "Peinture des rues…", "正在画街道…");
   Add("Encendiendo las luces…", "Turning on the lights…", "Acendendo as luzes…", "Allumage des lumières…", "正在开灯…");
   Add("Recorriendo el lugar…", "Walking around the place…", "Percorrendo o lugar…", "Visite du lieu…", "正在逛一逛这个地方…");
   Add("Revisando el camino…", "Checking the road…", "Revisando o caminho…", "Contrôle du chemin…", "正在检查道路…");
   Add("Mirando el horizonte…", "Looking at the horizon…", "Olhando o horizonte…", "Regard vers l'horizon…", "正在眺望地平线…");
   Add("Preparando todo…", "Preparing everything…", "Preparando tudo…", "Préparation de tout…", "正在准备一切…");
   Add("Buscando lo necesario…", "Gathering what is needed…", "Buscando o necessário…", "Recherche du nécessaire…", "正在准备所需物品…");
   Add("Empezando con calma…", "Starting calmly…", "Começando com calma…", "Démarrage en douceur…", "正在从容开始…");
   Add("Dándole forma…", "Giving it shape…", "Dando forma…", "Mise en forme…", "正在塑形…");
   Add("Ajustando los detalles…", "Adjusting the details…", "Ajustando os detalhes…", "Réglage des détails…", "正在调整细节…");
   Add("Guardándolo en su lugar…", "Putting it in its place…", "Guardando no lugar…", "Rangement à sa place…", "正在放到它的位置…");
   Add("Acomodando todo…", "Tidying everything…", "Arrumando tudo…", "Rangement de tout…", "正在整理一切…");
   Add("Dejándolo listo…", "Getting it ready…", "Deixando pronto…", "Préparation finale…", "正在准备就绪…");
   Add("Revisando que quedó bien…", "Checking that it turned out well…", "Revisando se ficou bem…", "Vérification du résultat…", "正在检查效果…");
   Add("Último vistazo…", "One last look…", "Última olhada…", "Dernier coup d'œil…", "最后看一眼…");
   Add("Casi listo…", "Almost ready…", "Quase pronto…", "Presque prêt…", "快好了…");
   Add("Plantilla PNG", "PNG template", "Modelo PNG", "Modèle PNG", "PNG 模板");
   Add("Importar diseño", "Import design", "Importar desenho", "Importer le design", "导入设计");
   Add("Guardar plantilla PNG", "Save PNG template", "Salvar modelo PNG", "Enregistrer le modèle PNG", "保存 PNG 模板");
   Add("Diseñador de ropa", "Clothing designer", "Designer de roupas", "Créateur de vêtements", "服装设计器");
   Add("Mi diseño", "My design", "Meu desenho", "Mon design", "我的设计");
   Add("Remera", "T-shirt", "Camiseta", "T-shirt", "T恤");
   Add("Buzo", "Sweatshirt", "Moletom", "Sweat-shirt", "卫衣");
   Add("Camisa", "Shirt", "Camisa", "Chemise", "衬衫");
   Add("Short", "Shorts", "Short", "Short", "短裤");
   Add("Pantalón", "Pants", "Calça", "Pantalon", "长裤");
   Add("Pollera", "Skirt", "Saia", "Jupe", "裙子");
   Add("Vestido", "Dress", "Vestido", "Robe", "连衣裙");
   Add("Top", "Top", "Top", "Top", "上衣");
   Add("Aceptar", "OK", "OK", "OK", "确定");
   Add("Buscar", "Search", "Buscar", "Rechercher", "搜索");
   Add("Todos los archivos", "All files", "Todos os arquivos", "Tous les fichiers", "所有文件");
   Add("Elegí el mod", "Choose the mod", "Escolha o mod", "Choisissez le mod", "选择模组");
   Add("Mods y modelos", "Mods and models", "Mods e modelos", "Mods et modèles", "模组和模型");
   Add("N U E V O   M O D", "N E W   M O D", "N O V O   M O D", "N O U V E A U   M O D", "新 模 组");
   Add("Soltá para cargarlo", "Drop to load it", "Solte para carregar", "Déposez pour le charger", "松开以加载");
   Add("Arrastrá tu mod acá", "Drag your mod here", "Arraste seu mod aqui", "Glissez votre mod ici", "把模组拖到这里");
   Add("Soltá el archivo o la carpeta — el juego se detecta solo.", "Drop the file or folder — the game is detected automatically.", "Solte o arquivo ou a pasta — o jogo é detectado automaticamente.", "Déposez le fichier ou le dossier — le jeu est détecté automatiquement.", "拖放文件或文件夹——游戏会自动识别。");
   Add("Elegir archivo", "Choose file", "Escolher arquivo", "Choisir un fichier", "选择文件");
   Add("Modelos 3D", "3D models", "Modelos 3D", "Modèles 3D", "3D 模型");
   Add("Modelo 3D", "3D model", "Modelo 3D", "Modèle 3D", "3D 模型");
   Add("VISTA PREVIA", "PREVIEW", "PRÉ-VISUALIZAÇÃO", "APERÇU", "预览");
   Add("Cargando mod", "Loading mod", "Carregando mod", "Chargement du mod", "正在加载模组");
   Add("Cargando…", "Loading…", "Carregando…", "Chargement…", "加载中…");
   Add("Tocá acá para cancelar la carga", "Click here to cancel loading", "Clique aqui para cancelar o carregamento", "Cliquez ici pour annuler le chargement", "点击此处取消加载");
   Add("Sin vista previa todavía", "No preview yet", "Sem pré-visualização ainda", "Pas encore d'aperçu", "尚无预览");
   Add("Cuando elijas un mod, acá se genera la vista previa 3D desde el archivo.", "When you choose a mod, the 3D preview is generated here from the file.", "Quando você escolher um mod, a pré-visualização 3D é gerada aqui a partir do arquivo.", "Quand vous choisirez un mod, l'aperçu 3D sera généré ici depuis le fichier.", "选择模组后，这里会根据文件生成 3D 预览。");
   Add("Cancelar carga", "Cancel loading", "Cancelar carregamento", "Annuler le chargement", "取消加载");
   Add("Exterior", "Exterior", "Exterior", "Extérieur", "外部");
   Add("Interior", "Interior", "Interior", "Intérieur", "内部");
   Add("Agrandar", "Enlarge", "Ampliar", "Agrandir", "放大");
   Add("Achicar", "Shrink", "Reduzir", "Réduire", "缩小");
   Add("Sin vista previa 3D", "No 3D preview", "Sem pré-visualização 3D", "Pas d'aperçu 3D", "无 3D 预览");
   Add("Este formato todavía no tiene preview 3D y el archivo no incluye foto.", "This format has no 3D preview yet and the file includes no photo.", "Este formato ainda não tem pré-visualização 3D e o arquivo não inclui foto.", "Ce format n'a pas encore d'aperçu 3D et le fichier ne contient aucune photo.", "此格式尚无 3D 预览，文件也不包含照片。");
   Add("Rotar · rueda zoom · ruedita cámara", "Rotate · wheel zoom · middle button camera", "Girar · roda zoom · botão do meio câmera", "Pivoter · molette zoom · bouton du milieu caméra", "旋转 · 滚轮缩放 · 中键移动相机");
   Add("Interior · arrastrá para mirar · rueda zoom · doble clic resetea", "Interior · drag to look · wheel zoom · double-click resets", "Interior · arraste para olhar · roda zoom · clique duplo redefine", "Intérieur · glissez pour regarder · molette zoom · double-clic réinitialise", "内部 · 拖动查看 · 滚轮缩放 · 双击重置");
   Add("Sin interior en el modelo · arrastrá para rotar el exterior", "No interior in the model · drag to rotate the exterior", "Sem interior no modelo · arraste para girar o exterior", "Pas d'intérieur dans le modèle · glissez pour pivoter l'extérieur", "模型没有内饰 · 拖动旋转外部");
   Add("Este modelo no trae interior: no hay tablero ni volante en el archivo.", "This model has no interior: there is no dashboard or steering wheel in the file.", "Este modelo não tem interior: não há painel nem volante no arquivo.", "Ce modèle n'a pas d'intérieur : il n'y a ni tableau de bord ni volant dans le fichier.", "此模型没有内饰：文件中没有仪表盘或方向盘。");
   Add("Vista previa 3D del archivo", "3D preview from the file", "Pré-visualização 3D do arquivo", "Aperçu 3D du fichier", "文件 3D 预览");
   Add("Modelo principal del mapa (no es el mapa completo)", "Main model of the map (not the whole map)", "Modelo principal do mapa (não é o mapa completo)", "Modèle principal de la carte (ce n'est pas la carte entière)", "地图主模型（不是完整地图）");
   Add("caché", "cache", "cache", "cache", "缓存");
   Add("Elegí un mod para empezar", "Choose a mod to start", "Escolha um mod para começar", "Choisissez un mod pour commencer", "选择一个模组开始");
   Add("El nombre y los datos aparecen acá.", "The name and details appear here.", "O nome e os dados aparecem aqui.", "Le nom et les informations apparaissent ici.", "名称和信息会显示在这里。");
   Add("Formato detectado", "Detected format", "Formato detectado", "Format détecté", "检测到的格式");
   Add("Modo de instalación", "Install mode", "Modo de instalação", "Mode d'installation", "安装模式");
   Add("Addon · auto nuevo", "Addon · new car", "Addon · carro novo", "Addon · nouvelle voiture", "Addon · 新车辆");
   Add("Addon", "Addon", "Addon", "Addon", "Addon");
   Add("Reemplazar auto", "Replace car", "Substituir carro", "Remplacer la voiture", "替换车辆");
   Add("Donante (tocá para elegir)", "Donor (click to choose)", "Doador (clique para escolher)", "Donneur (cliquez pour choisir)", "供体（点击选择）");
   Add("Auto a reemplazar (tocá para elegir)", "Car to replace (click to choose)", "Carro a substituir (clique para escolher)", "Voiture à remplacer (cliquez pour choisir)", "要替换的车辆（点击选择）");
   Add("Donante", "Donor", "Doador", "Donneur", "供体");
   Add("Auto a reemplazar", "Car to replace", "Carro a substituir", "Voiture à remplacer", "要替换的车辆");
   Add("Ropa / ped addon", "Clothing / ped addon", "Roupa / ped addon", "Vêtements / ped addon", "服装 / ped addon");
   Add("Mapa addon", "Map addon", "Mapa addon", "Carte addon", "地图 addon");
   Add("Vinilo", "Vinyl", "Vinil", "Vinyle", "贴纸");
   Add("Paquete", "Package", "Pacote", "Paquet", "包");
   Add("Se sugiere al cargar un mod", "Suggested when a mod is loaded", "Sugerido ao carregar um mod", "Suggéré au chargement d'un mod", "加载模组时建议");
   Add("Sin trainer: aparece en el tráfico.", "No trainer: it appears in traffic.", "Sem trainer: aparece no tráfego.", "Sans trainer : elle apparaît dans la circulation.", "无需修改器：会出现在交通中。");
   Add("Sin tráfico: spawn con trainer por nombre/hash.", "No traffic: spawn with a trainer by name/hash.", "Sem tráfego: spawn com trainer por nome/hash.", "Pas de circulation : spawn avec un trainer par nom/hash.", "不出现在交通中：用修改器按名称/哈希生成。");
   Add("Modelo interno", "Internal model", "Modelo interno", "Modèle interne", "内部模型");
   Add("Reemplaza", "Replaces", "Substitui", "Remplace", "替换");
   Add("archivos", "files", "arquivos", "fichiers", "个文件");
   Add("Puertas", "Doors", "Portas", "Portes", "车门");
   Add("Peso", "Weight", "Peso", "Poids", "重量");
   Add("puertas", "doors", "portas", "portes", "扇门");
   Add("— (no viene en el archivo)", "— (not in the file)", "— (não vem no arquivo)", "— (absent du fichier)", "—（文件中没有）");
   Add("info del mod", "mod info", "info do mod", "infos du mod", "模组信息");
   Add("Mod sin nombre", "Unnamed mod", "Mod sem nome", "Mod sans nom", "未命名模组");
   Add("Desconocido", "Unknown", "Desconhecido", "Inconnu", "未知");
   Add("Convertir e instalar", "Convert and install", "Converter e instalar", "Convertir et installer", "转换并安装");
   Add("Convertir e instalar (addon)", "Convert and install (addon)", "Converter e instalar (addon)", "Convertir et installer (addon)", "转换并安装（addon）");
   Add("Convertir e instalar (reemplazo)", "Convert and install (replace)", "Converter e instalar (substituição)", "Convertir et installer (remplacement)", "转换并安装（替换）");
   Add("Instalar en el runner", "Install in the runner", "Instalar no runner", "Installer dans le runner", "安装到运行器");
   Add("Reemplazar en el runner", "Replace in the runner", "Substituir no runner", "Remplacer dans le runner", "在运行器中替换");
   Add("Instalar paquete", "Install package", "Instalar pacote", "Installer le paquet", "安装包");
   Add("Instalar ropa (addon)", "Install clothing (addon)", "Instalar roupa (addon)", "Installer les vêtements (addon)", "安装服装（addon）");
   Add("Instalar mapa (addon)", "Install map (addon)", "Instalar mapa (addon)", "Installer la carte (addon)", "安装地图（addon）");
   Add("Instalar vinilo", "Install vinyl", "Instalar vinil", "Installer le vinyle", "安装贴纸");
   Add("Informar (falta estructura)", "Report (structure missing)", "Informar (falta estrutura)", "Rapport (structure manquante)", "报告（缺少结构）");
   Add("Informar (sin modelo convertible)", "Report (no convertible model)", "Informar (sem modelo conversível)", "Rapport (aucun modèle convertible)", "报告（无可转换模型）");
   Add("Informar (todavía no instala)", "Report (does not install yet)", "Informar (ainda não instala)", "Rapport (n'installe pas encore)", "报告（尚不安装）");
   Add("Preparar e informar", "Prepare and report", "Preparar e informar", "Préparer et rapporter", "准备并报告");
   Add("Informar", "Report", "Informar", "Rapport", "报告");
   Add("Limpiar", "Clear", "Limpar", "Effacer", "清除");

   Add("Nombre en el trainer (editable)", "Trainer name (editable)", "Nome no trainer (editavel)", "Nom dans le trainer (modifiable)", "Trainer name (editable)");
   Add("Nombre en el trainer: no hace falta (reemplazo)", "Trainer name: not needed (replace)", "Nome no trainer: nao precisa (substituicao)", "Nom dans le trainer : inutile (remplacement)", "Trainer name: not needed (replace)");
   Add("Se busca asi en el trainer", "Search it like this in the trainer", "Busque assim no trainer", "Cherchez-le ainsi dans le trainer", "Search it like this in the trainer");
   Add("Modo de instalacion", "Install mode", "Modo de instalacao", "Mode d'installation", "Install mode");
   Add("Donante (toca para elegir)", "Donor (tap to choose)", "Doador (toque para escolher)", "Donneur (touchez pour choisir)", "Donor (tap to choose)");
   Add("Addon o reemplazo · vos elegís antes de convertir", "Addon or replace · you choose before converting", "Addon ou substituição · você escolhe antes de converter", "Addon ou remplacement · vous choisissez avant de convertir", "Addon 或替换 · 转换前由你选择");
   Add("La app convierte a .zft e instala loose reemplazando el auto elegido", "The app converts to .zft and installs loose, replacing the chosen car", "O app converte para .zft e instala loose substituindo o carro escolhido", "L'app convertit en .zft et installe en loose en remplaçant la voiture choisie", "应用会转换为 .zft 并以 loose 方式安装，替换所选车辆");
   Add("La app convierte a .zft, registra el addon y lo instala sin paso manual", "The app converts to .zft, registers the addon and installs it with no manual step", "O app converte para .zft, registra o addon e o instala sem etapa manual", "L'app convertit en .zft, enregistre l'addon et l'installe sans étape manuelle", "应用会转换为 .zft、注册 addon 并自动安装，无需手动步骤");
   Add("Instalación loose · desactivándolo vuelve el auto original", "Loose install · disabling it brings the original car back", "Instalação loose · desativando volta o carro original", "Installation loose · la désactiver ramène la voiture d'origine", "Loose 安装 · 禁用后恢复原车");
   Add("Instalación loose en segundos · sin tocar tus archivos originales", "Loose install in seconds · tus archivos originales untouched", "Instalação loose em segundos · sem tocar tus archivos originales", "Installation loose en quelques secondes · tus archivos originales intact", "数秒 loose 安装 · 不触碰 tus archivos originales");
   Add("Todavía no se instala: se genera el informe, sin humo", "Not installed yet: a report is generated, no smoke", "Ainda não instala: gera-se o relatório, sem fumaça", "Pas encore installé : un rapport est généré, sans fumée", "尚不安装：只生成报告，不夸大");
   Add("Se instala como paquete GTA VI en su categoría.", "Installed as a GTA VI package in its category.", "Instala-se como pacote GTA VI na sua categoria.", "Installé comme paquet GTA VI dans sa catégorie.", "作为 GTA VI 包安装到其类别中。");
   Add("Se instala como ped addon con nombre propio; no reemplaza a nadie.", "Installed as a ped addon with its own name; it replaces nobody.", "Instala-se como ped addon com nome próprio; não substitui ninguém.", "Installé comme ped addon avec son propre nom ; il ne remplace personne.", "作为带独立名称的 ped addon 安装；不替换任何人。");
   Add("Se instala como lugar nuevo; al convertir confirmás el punto.", "Installed as a new place; you confirm the point when converting.", "Instala-se como lugar novo; ao converter você confirma o ponto.", "Installé comme nouveau lieu ; vous confirmez le point à la conversion.", "作为新地点安装；转换时确认位置点。");
   Add("Se instala como paquete; el vinilo va sobre cualquier auto.", "Installed as a package; the vinyl goes on any car.", "Instala-se como pacote; o vinil vai em qualquer carro.", "Installé comme paquet ; le vinyle va sur n'importe quelle voiture.", "作为包安装；贴纸可用于任何车辆。");
   Add("No trae la estructura necesaria para instalarlo honesto.", "It does not have the structure needed to install it honestly.", "Não traz a estrutura necessária para instalá-lo honestamente.", "Il n'a pas la structure nécessaire pour l'installer honnêtement.", "它没有诚实安装所需的结构。");
   Add("Una textura de ropa suelta sin estructura de ped (.ydd/.yft/.ytd o paquete) no alcanza para instalarla como addon honesto.", "A loose clothing texture without ped structure (.ydd/.yft/.ytd or package) is not enough to install it as an honest addon.", "Uma textura de roupa solta sem estrutura de ped (.ydd/.yft/.ytd ou pacote) não basta para instalá-la como addon honesto.", "Une texture de vêtement seule sans structure de ped (.ydd/.yft/.ytd ou paquet) ne suffit pas pour l'installer comme addon honnête.", "没有 ped 结构（.ydd/.yft/.ytd 或包）的单独服装纹理不足以作为真正的 addon 安装。");
   Add("Un vinilo suelto sin paquete ni slot ttdb destino no se puede instalar honesto: no se sabe sobre qué textura va.", "A loose vinyl without a package or target ttdb slot cannot be installed honestly: it is unknown which texture it goes on.", "Um vinil solto sem pacote nem slot ttdb de destino não pode ser instalado honestamente: não se sabe sobre qual textura vai.", "Un vinyle seul sans paquet ni slot ttdb cible ne peut pas être installé honnêtement : on ne sait pas sur quelle texture il va.", "没有包或目标 ttdb 槽位的单独贴纸无法诚实安装：不知道它应贴在哪张纹理上。");
   Add("GTA VI (.zft listo)", "GTA VI (.zft ready)", "GTA VI (.zft pronto)", "GTA VI (.zft prêt)", "GTA VI（.zft 就绪）");
   Add("Paquete GTA VI (vicerpf)", "GTA VI package (vicerpf)", "Pacote GTA VI (vicerpf)", "Paquet GTA VI (vicerpf)", "GTA VI 包（vicerpf）");
   Add("Paquete GTA VI", "GTA VI package", "Pacote GTA VI", "Paquet GTA VI", "GTA VI 包");
   Add("GTA V (mapa .ymap/.ytyp)", "GTA V (map .ymap/.ytyp)", "GTA V (mapa .ymap/.ytyp)", "GTA V (carte .ymap/.ytyp)", "GTA V（地图 .ymap/.ytyp）");
   Add("GTA V (ropa/ped .ydd)", "GTA V (clothing/ped .ydd)", "GTA V (roupa/ped .ydd)", "GTA V (vêtements/ped .ydd)", "GTA V（服装/ped .ydd）");
   Add("Modelo 3D genérico (glTF/GLB)", "Generic 3D model (glTF/GLB)", "Modelo 3D genérico (glTF/GLB)", "Modèle 3D générique (glTF/GLB)", "通用 3D 模型（glTF/GLB）");
   Add("Modelo 3D genérico (.obj)", "Generic 3D model (.obj)", "Modelo 3D genérico (.obj)", "Modèle 3D générique (.obj)", "通用 3D 模型（.obj）");
   Add("Modelo 3D genérico (.fbx)", "Generic 3D model (.fbx)", "Modelo 3D genérico (.fbx)", "Modèle 3D générique (.fbx)", "通用 3D 模型（.fbx）");
   Add("Modelo 3D genérico (.dae)", "Generic 3D model (.dae)", "Modelo 3D genérico (.dae)", "Modèle 3D générique (.dae)", "通用 3D 模型（.dae）");
   Add("Blender (.blend, solo detección)", "Blender (.blend, detection only)", "Blender (.blend, só detecção)", "Blender (.blend, détection seulement)", "Blender（.blend，仅检测）");
   Add("Todos", "All", "Todos", "Tous", "全部");
   Add("Vehículos", "Vehicles", "Veículos", "Véhicules", "车辆");
   Add("Ropa", "Clothing", "Roupas", "Vêtements", "服装");
   Add("Mapas", "Maps", "Mapas", "Cartes", "地图");
   Add("Vinilos", "Vinyls", "Vinilos", "Vinyles", "贴纸");
   Add("Otros", "Others", "Outros", "Autres", "其他");
   Add("B I B L I O T E C A", "L I B R A R Y", "B I B L I O T E C A", "B I B L I O T H È Q U E", "模 组 库");
   Add("Activá, desactivá o revisá cada mod de tu runner.", "Enable, disable or review every mod in your runner.", "Ative, desative ou revise cada mod do seu runner.", "Activez, désactivez ou examinez chaque mod de votre runner.", "启用、禁用或查看运行器中的每个模组。");
   Add("0 mods", "0 mods", "0 mods", "0 mods", "0 个模组");
   Add("Buscar por nombre…", "Search by name…", "Buscar por nome…", "Rechercher par nom…", "按名称搜索…");
   Add("Activar categoría", "Enable category", "Ativar categoria", "Activer la catégorie", "启用类别");
   Add("Desactivar categoría", "Disable category", "Desativar categoria", "Désactiver la catégorie", "禁用类别");
   Add("Abrir carpeta", "Open folder", "Abrir pasta", "Ouvrir le dossier", "打开文件夹");
   Add("Activar", "Enable", "Ativar", "Activer", "启用");
   Add("Desactivar", "Disable", "Desativar", "Désactiver", "禁用");
   Add("Borrar…", "Delete…", "Excluir…", "Supprimer…", "删除…");
   Add("Borrar", "Delete", "Excluir", "Supprimer", "删除");
   Add("Reinstalar…", "Reinstall…", "Reinstalar…", "Réinstaller…", "重新安装…");
   Add("Cambiar nombre…", "Rename…", "Renomear…", "Renommer…", "重命名…");
   Add("Fecha", "Date", "Data", "Date", "日期");
   Add("Todas", "All dates", "Todas", "Toutes", "全部日期");
   Add("Hoy", "Today", "Hoje", "Aujourd'hui", "今天");
   Add("Esta semana", "This week", "Esta semana", "Cette semaine", "本周");
   Add("Este mes", "This month", "Este mês", "Ce mois", "本月");
   Add("Recientes", "Newest", "Recentes", "Récents", "最新");
   Add("Antiguos", "Oldest", "Antigos", "Anciens", "最旧");
   Add("Fecha de instalación desconocida", "Install date unknown", "Data de instalação desconhecida", "Date d'installation inconnue", "安装日期未知");
   Add("Buscar actualizaciones", "Check for updates", "Buscar atualizações", "Rechercher des mises à jour", "检查更新");
   Add("Actualizaciones desde GitHub, sin cuenta ni token. Nada se instala sin tu clic.", "Updates from GitHub, no account or token. Nothing installs without your click.", "Atualizações do GitHub, sem conta nem token. Nada se instala sem seu clique.", "Mises à jour depuis GitHub, sans compte ni jeton. Rien ne s'installe sans votre clic.", "通过 GitHub 更新，无需账户或令牌。未经点击不会安装任何内容。");
   Add("Versión 1.6.12  ·  para cualquier runner de GTA VI", "Version 1.6.12  ·  for any GTA VI runner", "Versão 1.6.12  ·  para qualquer runner de GTA VI", "Version 1.6.12  ·  pour n'importe quel runner GTA VI", "版本 1.6.12  ·  适用于任何 GTA VI runner");
   Add("Cambiar nombre", "Rename", "Renomear", "Renommer", "重命名");
   Add("Solo cambia cómo se ve en tu biblioteca. El nombre en el trainer queda igual.", "Only changes how it looks in your library. The trainer name stays the same.", "Só muda como aparece na sua biblioteca. O nome no trainer continua igual.", "Change seulement l'affichage dans votre bibliothèque. Le nom dans le trainer ne change pas.", "只改变它在库中的显示名称，训练器中的名称保持不变。");
   Add("Guardar", "Save", "Salvar", "Enregistrer", "保存");
   Add("Nombre cambiado a ", "Renamed to ", "Nome alterado para ", "Renommé en ", "已重命名为 ");
   Add("No se pudo cambiar el nombre: ", "Could not rename: ", "Não foi possível renomear: ", "Impossible de renommer : ", "无法重命名：");
   Add("Borrar mod", "Delete mod", "Excluir mod", "Supprimer le mod", "删除模组");
   Add("¿Borrar este mod?", "Delete this mod?", "Excluir este mod?", "Supprimer ce mod ?", "删除这个模组？");
   Add("Elegí prenda", "Choose garment", "Escolha a peça", "Choisir le vêtement", "选择服装");
   Add("Catálogo de ropa del juego", "Game clothing catalog", "Catálogo de roupas do jogo", "Catalogue de vêtements du jeu", "游戏服装目录");
   Add("Buscar prenda…", "Search garment…", "Buscar peça…", "Rechercher un vêtement…", "搜索服装…");
   Add("Buscando la prenda…","Finding the garment…","Procurando a peça…","Cherchant le vêtement…","寻找服装…");
   Add("Eligiendo la tela…","Choosing the fabric…","Escolhendo o tecido…","Choisissant le tissu…","挑选布料…");
   Add("Preparando el probador…","Preparing the fitting room…","Preparando o provador…","Préparant la cabine…","准备试衣间…");
   Add("Sacando la cinta métrica…","Getting the tape measure…","Pegando a fita métrica…","Sortant le mètre…","拿出卷尺…");
   Add("Mirando los colores…","Checking the colors…","Olhando as cores…","Regardant les couleurs…","查看颜色…");
   Add("Abriendo el armario…","Opening the wardrobe…","Abrindo o armário…","Ouvrant l'armoire…","打开衣柜…");
   Add("Buscando las tijeras…","Finding the scissors…","Procurando a tesoura…","Cherchant les ciseaux…","寻找剪刀…");
   Add("Enhebrando la aguja…","Threading the needle…","Passando a linha na agulha…","Enfilant l'aiguille…","穿针引线…");
   Add("Revisando el talle…","Checking the size…","Conferindo o tamanho…","Vérifiant la taille…","检查尺码…");
   Add("Sacudiendo el polvo…","Shaking off the dust…","Sacudindo a poeira…","Secouant la poussière…","抖掉灰尘…");
   Add("Cortando la tela…","Cutting the fabric…","Cortando o tecido…","Coupant le tissu…","裁剪布料…");
   Add("Cosiendo los bordes…","Sewing the edges…","Costurando as bordas…","Cousant les bords…","缝制边缘…");
   Add("Probando el calce…","Trying the fit…","Provando o caimento…","Essayant l'ajustement…","试穿合身度…");
   Add("Marcando con tiza…","Marking with chalk…","Marcando com giz…","Marquant à la craie…","用粉笔标记…");
   Add("Ajustando las mangas…","Adjusting the sleeves…","Ajustando as mangas…","Ajustant les manches…","调整袖子…");
   Add("Cosiendo el dobladillo…","Sewing the hem…","Costurando a bainha…","Cousant l'ourlet…","缝下摆…");
   Add("Estampando el diseño…","Printing the design…","Estampando o desenho…","Imprimant le motif…","印制图案…");
   Add("Alineando el dibujo…","Aligning the artwork…","Alinhando o desenho…","Alignant le motif…","对齐图案…");
   Add("Rematando las costuras…","Finishing the seams…","Arrematando as costuras…","Finissant les coutures…","收尾缝线…");
   Add("Probando en el maniquí…","Trying it on the mannequin…","Provando no manequim…","Essayant sur le mannequin…","在模特上试穿…");
   Add("Planchando la prenda…","Ironing the garment…","Passando a peça…","Repassant le vêtement…","熨烫服装…");
   Add("Colgándola en el armario…","Hanging it in the wardrobe…","Pendurando no armário…","La rangeant dans l'armoire…","挂进衣柜…");
   Add("Acomodando el perchero…","Arranging the rack…","Arrumando a arara…","Rangeant le portant…","整理衣架…");
   Add("Guardándola con cuidado…","Storing it carefully…","Guardando com cuidado…","La rangeant avec soin…","小心收好…");
   Add("Poniéndola en la percha…","Putting it on a hanger…","Colocando no cabide…","La mettant sur un cintre…","挂上衣架…");
   Add("Doblándola prolijo…","Folding it neatly…","Dobrando direitinho…","La pliant soigneusement…","整齐折叠…");
   Add("Etiquetando la prenda…","Labeling the garment…","Etiquetando a peça…","Étiquetant le vêtement…","给服装贴标签…");
   Add("Llevándola al probador…","Taking it to the fitting room…","Levando ao provador…","L'apportant à la cabine…","送到试衣间…");
   Add("Acomodando el cajón…","Arranging the drawer…","Arrumando a gaveta…","Rangeant le tiroir…","整理抽屉…");
   Add("Dejándola lista para salir…","Getting it ready to wear…","Deixando pronta para usar…","La préparant à porter…","准备好穿上…");
   Add("Revisando las costuras…","Checking the seams…","Conferindo as costuras…","Vérifiant les coutures…","检查缝线…");
   Add("Mirando cómo queda puesto…","Seeing how it looks on…","Vendo como fica no corpo…","Regardant le rendu porté…","看上身效果…");
   Add("Último vistazo al espejo…","Last look in the mirror…","Última olhada no espelho…","Dernier coup d'œil au miroir…","最后照镜子…");
   Add("Buscando hilos sueltos…","Looking for loose threads…","Procurando fios soltos…","Cherchant les fils libres…","寻找线头…");
   Add("Probando los botones…","Testing the buttons…","Testando os botões…","Testant les boutons…","检查纽扣…");
   Add("Revisando el cierre…","Checking the zipper…","Conferindo o zíper…","Vérifiant la fermeture…","检查拉链…");
   Add("Mirando el estampado…","Checking the print…","Olhando a estampa…","Regardant l'imprimé…","查看印花…");
   Add("Ajustando el cuello…","Adjusting the collar…","Ajustando a gola…","Ajustant le col…","调整领口…");
   Add("Sacudiendo las arrugas…","Shaking out the wrinkles…","Sacudindo os amassados…","Secouant les plis…","抖平褶皱…");
   Add("Dando el visto bueno…","Giving it the thumbs up…","Dando o visto bom…","Donnant le feu vert…","确认没问题…");
   Add("Buscando el vinilo…","Finding the vinyl…","Procurando o vinil…","Cherchant le vinyle…","寻找贴纸…");
   Add("Limpiando el vidrio…","Cleaning the glass…","Limpando o vidro…","Nettoyant la vitre…","清洁玻璃…");
   Add("Preparando la espátula…","Preparing the squeegee…","Preparando a espátula…","Préparant la raclette…","准备刮板…");
   Add("Midiendo el lugar…","Measuring the spot…","Medindo o lugar…","Mesurant l'emplacement…","测量位置…");
   Add("Sacando el polvo…","Removing the dust…","Tirando a poeira…","Enlevant la poussière…","除尘…");
   Add("Eligiendo la esquina…","Choosing the corner…","Escolhendo o canto…","Choisissant le coin…","选择角落…");
   Add("Buscando la cinta…","Finding the tape…","Procurando a fita…","Cherchant le ruban…","寻找胶带…");
   Add("Mirando el reflejo…","Checking the reflection…","Olhando o reflexo…","Regardant le reflet…","查看反光…");
   Add("Preparando el rociador…","Preparing the spray…","Preparando o borrifador…","Préparant le spray…","准备喷雾…");
   Add("Desenrollando el vinilo…","Unrolling the vinyl…","Desenrolando o vinil…","Déroulant le vinyle…","展开贴纸…");
   Add("Recortando el vinilo…","Cutting the vinyl…","Recortando o vinil…","Découpant le vinyle…","裁剪贴纸…");
   Add("Preparando el adhesivo…","Preparing the adhesive…","Preparando o adesivo…","Préparant l'adhésif…","准备胶水…");
   Add("Midiendo el vidrio…","Measuring the glass…","Medindo o vidro…","Mesurant la vitre…","测量玻璃…");
   Add("Alineando el diseño…","Aligning the design…","Alinhando o desenho…","Alignant le motif…","对齐图案…");
   Add("Recortando los bordes…","Trimming the edges…","Recortando as bordas…","Recoupant les bords…","修剪边缘…");
   Add("Quitando el papel…","Removing the backing…","Tirando o papel…","Retirant le papier…","撕掉背纸…");
   Add("Estirando sin arrugas…","Stretching without wrinkles…","Esticando sem amassar…","Étirant sans plis…","拉平无褶…");
   Add("Marcando el centro…","Marking the center…","Marcando o centro…","Marquant le centre…","标记中心…");
   Add("Preparando la plantilla…","Preparing the template…","Preparando o molde…","Préparant le gabarit…","准备模板…");
   Add("Revisando el tamaño…","Checking the size…","Conferindo o tamanho…","Vérifiant la taille…","检查尺寸…");
   Add("Acomodando el vinilo…","Positioning the vinyl…","Acomodando o vinil…","Positionnant le vinyle…","调整贴纸位置…");
   Add("Pegándolo despacito…","Sticking it slowly…","Colando devagarinho…","Le collant doucement…","慢慢贴上…");
   Add("Pasando la espátula…","Running the squeegee…","Passando a espátula…","Passant la raclette…","用刮板刮平…");
   Add("Sacando las burbujas…","Removing the bubbles…","Tirando as bolhas…","Enlevant les bulles…","去除气泡…");
   Add("Pegando las esquinas…","Sticking the corners…","Colando os cantos…","Collant les coins…","贴好边角…");
   Add("Alisando la superficie…","Smoothing the surface…","Alisando a superfície…","Lissant la surface…","抚平表面…");
   Add("Retirando la cinta…","Removing the tape…","Retirando a fita…","Retirant le ruban…","撕掉胶带…");
   Add("Presionando los bordes…","Pressing the edges…","Pressionando as bordas…","Pressant les bords…","压紧边缘…");
   Add("Limpiando el excedente…","Cleaning the excess…","Limpando o excesso…","Nettoyant l'excès…","清理多余部分…");
   Add("Dejándolo secar…","Letting it dry…","Deixando secar…","Le laissant sécher…","让它晾干…");
   Add("Mirando si quedó derecho…","Checking if it's straight…","Vendo se ficou reto…","Vérifiant s'il est droit…","看是否贴直…");
   Add("Revisando las burbujas…","Checking for bubbles…","Conferindo as bolhas…","Vérifiant les bulles…","检查气泡…");
   Add("Último vistazo al vidrio…","Last look at the glass…","Última olhada no vidro…","Dernier coup d'œil à la vitre…","最后看玻璃…");
   Add("Revisando las esquinas…","Checking the corners…","Conferindo os cantos…","Vérifiant les coins…","检查边角…");
   Add("Mirando de lejos…","Looking from afar…","Olhando de longe…","Regardant de loin…","远看效果…");
   Add("Buscando arrugas…","Looking for wrinkles…","Procurando amassados…","Cherchant les plis…","寻找褶皱…");
   Add("Pasando la mano…","Running a hand over it…","Passando a mão…","Passant la main…","用手摸平…");
   Add("Revisando el brillo…","Checking the shine…","Conferindo o brilho…","Vérifiant la brillance…","检查光泽…");
   Add("Mirando el ángulo…","Checking the angle…","Olhando o ângulo…","Vérifiant l'angle…","检查角度…");
   Add("Buscando el lugar…","Finding the place…","Procurando o lugar…","Cherchant l'endroit…","寻找地点…");
   Add("Abriendo el mapa…","Opening the map…","Abrindo o mapa…","Ouvrant la carte…","打开地图…");
   Add("Preparando el terreno…","Preparing the terrain…","Preparando o terreno…","Préparant le terrain…","准备地形…");
   Add("Marcando la esquina…","Marking the corner…","Marcando a esquina…","Marquant le coin…","标记街角…");
   Add("Mirando el barrio…","Checking the neighborhood…","Olhando o bairro…","Regardant le quartier…","查看街区…");
   Add("Buscando la entrada…","Finding the entrance…","Procurando a entrada…","Cherchant l'entrée…","寻找入口…");
   Add("Midiendo el lote…","Measuring the lot…","Medindo o lote…","Mesurant le terrain…","测量地块…");
   Add("Sacando la brújula…","Getting the compass…","Pegando a bússola…","Sortant la boussole…","拿出指南针…");
   Add("Revisando el plano…","Checking the blueprint…","Conferindo a planta…","Vérifiant le plan…","检查图纸…");
   Add("Eligiendo el punto…","Choosing the spot…","Escolhendo o ponto…","Choisissant le point…","选择地点…");
   Add("Dibujando el plano…","Drawing the blueprint…","Desenhando a planta…","Dessinant le plan…","绘制图纸…");
   Add("Marcando el terreno…","Marking the terrain…","Marcando o terreno…","Marquant le terrain…","标记地形…");
   Add("Midiendo la esquina…","Measuring the corner…","Medindo a esquina…","Mesurant le coin…","测量街角…");
   Add("Levantando los cimientos…","Laying the foundations…","Levantando as fundações…","Posant les fondations…","打地基…");
   Add("Trazando las calles…","Tracing the streets…","Traçando as ruas…","Traçant les rues…","规划街道…");
   Add("Ubicando las puertas…","Placing the doors…","Posicionando as portas…","Plaçant les portes…","放置门…");
   Add("Acomodando las ventanas…","Arranging the windows…","Arrumando as janelas…","Rangeant les fenêtres…","安排窗户…");
   Add("Plantando los postes…","Planting the poles…","Plantando os postes…","Plantant les poteaux…","竖起杆子…");
   Add("Dibujando los senderos…","Drawing the paths…","Desenhando os caminhos…","Dessinant les chemins…","绘制小路…");
   Add("Nivelando el suelo…","Leveling the ground…","Nivelando o solo…","Nivelant le sol…","平整地面…");
   Add("Levantando las paredes…","Raising the walls…","Levantando as paredes…","Élevant les murs…","砌墙…");
   Add("Plantando los árboles…","Planting the trees…","Plantando as árvores…","Plantant les arbres…","种树…");
   Add("Pintando las calles…","Painting the streets…","Pintando as ruas…","Peignant les rues…","刷街道…");
   Add("Encendiendo las luces…","Turning on the lights…","Acendendo as luzes…","Allumant les lumières…","打开灯光…");
   Add("Colocando los muebles…","Placing the furniture…","Colocando os móveis…","Plaçant les meubles…","摆放家具…");
   Add("Abriendo las puertas…","Opening the doors…","Abrindo as portas…","Ouvrant les portes…","打开门…");
   Add("Pavimentando la entrada…","Paving the entrance…","Pavimentando a entrada…","Pavant l'entrée…","铺入口…");
   Add("Colgando los carteles…","Hanging the signs…","Pendurando as placas…","Accrochant les panneaux…","挂招牌…");
   Add("Regando el jardín…","Watering the garden…","Regando o jardim…","Arrosant le jardin…","浇花园…");
   Add("Barriendo la vereda…","Sweeping the sidewalk…","Varrendo a calçada…","Balayant le trottoir…","扫人行道…");
   Add("Recorriendo el lugar…","Walking the place…","Percorrendo o lugar…","Parcourant l'endroit…","巡视地点…");
   Add("Revisando el camino…","Checking the path…","Conferindo o caminho…","Vérifiant le chemin…","检查道路…");
   Add("Mirando el horizonte…","Looking at the horizon…","Olhando o horizonte…","Regardant l'horizon…","眺望地平线…");
   Add("Probando las puertas…","Testing the doors…","Testando as portas…","Testant les portes…","测试门…");
   Add("Revisando las luces…","Checking the lights…","Conferindo as luzes…","Vérifiant les lumières…","检查灯光…");
   Add("Mirando desde arriba…","Looking from above…","Olhando de cima…","Regardant d'en haut…","从上方看…");
   Add("Buscando rincones…","Looking for corners…","Procurando cantinhos…","Cherchant les recoins…","寻找角落…");
   Add("Probando la entrada…","Testing the entrance…","Testando a entrada…","Testant l'entrée…","测试入口…");
   Add("Revisando el jardín…","Checking the garden…","Conferindo o jardim…","Vérifiant le jardin…","检查花园…");
   Add("Preparando el garage…","Preparing the garage…","Preparando a garagem…","Préparant le garage…","准备车库…");
   Add("Buscando las herramientas…","Finding the tools…","Procurando as ferramentas…","Cherchant les outils…","寻找工具…");
   Add("Abriendo el portón…","Opening the gate…","Abrindo o portão…","Ouvrant le portail…","打开大门…");
   Add("Sacando el gato…","Getting the jack…","Pegando o macaco…","Sortant le cric…","拿出千斤顶…");
   Add("Mirando el capó…","Checking the hood…","Olhando o capô…","Regardant le capot…","查看引擎盖…");
   Add("Buscando las llaves…","Finding the keys…","Procurando as chaves…","Cherchant les clés…","寻找钥匙…");
   Add("Revisando las ruedas…","Checking the wheels…","Conferindo as rodas…","Vérifiant les roues…","检查车轮…");
   Add("Abriendo la caja de herramientas…","Opening the toolbox…","Abrindo a caixa de ferramentas…","Ouvrant la boîte à outils…","打开工具箱…");
   Add("Poniendo música en el taller…","Putting music in the shop…","Colocando música na oficina…","Mettant de la musique dans l'atelier…","在车间放音乐…");
   Add("Sirviendo un mate…","Pouring a mate…","Servindo um mate…","Servant un maté…","倒一杯马黛茶…");
   Add("Lustrando la carrocería…","Polishing the body…","Polindo a carroceria…","Polissant la carrosserie…","抛光车身…");
   Add("Ajustando las puertas…","Adjusting the doors…","Ajustando as portas…","Ajustant les portes…","调整车门…");
   Add("Inflando las ruedas…","Inflating the wheels…","Enchendo os pneus…","Gonflant les pneus…","给轮胎充气…");
   Add("Puliendo los faros…","Polishing the headlights…","Polindo os faróis…","Polissant les phares…","抛光大灯…");
   Add("Alineando el paragolpes…","Aligning the bumper…","Alinhando o para-choque…","Alignant le pare-chocs…","对齐保险杠…");
   Add("Ajustando los espejos…","Adjusting the mirrors…","Ajustando os espelhos…","Ajustant les rétroviseurs…","调整后视镜…");
   Add("Pintando los detalles…","Painting the details…","Pintando os detalhes…","Peignant les détails…","涂细节…");
   Add("Atornillando las llantas…","Bolting the rims…","Aparafusando as rodas…","Boulonnant les jantes…","拧紧轮毂…");
   Add("Probando la suspensión…","Testing the suspension…","Testando a suspensão…","Testant la suspension…","测试悬挂…");
   Add("Limpiando los vidrios…","Cleaning the windows…","Limpando os vidros…","Nettoyant les vitres…","清洁车窗…");
   Add("Guardándolo en el garage…","Parking it in the garage…","Guardando na garagem…","Le rangeant dans le garage…","停进车库…");
   Add("Acomodando el espejo…","Adjusting the mirror…","Acomodando o espelho…","Ajustant le rétroviseur…","调整后视镜…");
   Add("Dejándolo listo para salir…","Getting it ready to roll…","Deixando pronto para sair…","Le préparant à partir…","准备出发…");
   Add("Estacionando despacito…","Parking slowly…","Estacionando devagarinho…","Se garant doucement…","慢慢停车…");
   Add("Cerrando las puertas…","Closing the doors…","Fechando as portas…","Fermant les portes…","关上车门…");
   Add("Guardando las herramientas…","Putting the tools away…","Guardando as ferramentas…","Rangeant les outils…","收好工具…");
   Add("Anotándolo en la lista…","Writing it on the list…","Anotando na lista…","L'inscrivant sur la liste…","记在清单上…");
   Add("Poniéndole la patente…","Putting the plate on…","Colocando a placa…","Mettant la plaque…","装上车牌…");
   Add("Dejando el tanque lleno…","Filling the tank…","Deixando o tanque cheio…","Faisant le plein…","加满油箱…");
   Add("Revisando que arranque…","Checking it starts…","Conferindo se liga…","Vérifiant qu'elle démarre…","检查能否启动…");
   Add("Mirando las ruedas…","Looking at the wheels…","Olhando as rodas…","Regardant les roues…","查看车轮…");
   Add("Último vistazo al garage…","Last look at the garage…","Última olhada na garagem…","Dernier coup d'œil au garage…","最后看车库…");
   Add("Probando las luces…","Testing the lights…","Testando as luzes…","Testant les lumières…","测试灯光…");
   Add("Escuchando el motor…","Listening to the engine…","Ouvindo o motor…","Écoutant le moteur…","听引擎声…");
   Add("Revisando los espejos…","Checking the mirrors…","Conferindo os espelhos…","Vérifiant les rétroviseurs…","检查后视镜…");
   Add("Probando la bocina…","Testing the horn…","Testando a buzina…","Testant le klaxon…","测试喇叭…");
   Add("Mirando la pintura…","Checking the paint…","Olhando a pintura…","Regardant la peinture…","查看车漆…");
   Add("Dando una vuelta manzana…","Taking it around the block…","Dando uma volta no quarteirão…","Faisant un tour du pâté de maisons…","绕街区一圈…");
   Add("Preparando todo…","Preparing everything…","Preparando tudo…","Préparant tout…","准备一切…");
   Add("Buscando lo necesario…","Finding what's needed…","Procurando o necessário…","Cherchant le nécessaire…","寻找所需物品…");
   Add("Empezando con calma…","Starting calmly…","Começando com calma…","Commençant calmement…","平静开始…");
   Add("Ordenando la mesa…","Tidying the table…","Arrumando a mesa…","Rangeant la table…","整理桌子…");
   Add("Leyendo las instrucciones…","Reading the instructions…","Lendo as instruções…","Lisant les instructions…","阅读说明…");
   Add("Haciendo lugar…","Making room…","Fazendo espaço…","Faisant de la place…","腾出空间…");
   Add("Revisando la lista…","Checking the list…","Conferindo a lista…","Vérifiant la liste…","检查清单…");
   Add("Preparando un café…","Making a coffee…","Preparando um café…","Préparant un café…","准备咖啡…");
   Add("Abriendo la caja…","Opening the box…","Abrindo a caixa…","Ouvrant la boîte…","打开盒子…");
   Add("Dándole forma…","Shaping it…","Dando forma…","Lui donnant forme…","塑造形状…");
   Add("Ajustando los detalles…","Adjusting the details…","Ajustando os detalhes…","Ajustant les détails…","调整细节…");
   Add("Armando las piezas…","Assembling the pieces…","Montando as peças…","Assemblant les pièces…","组装部件…");
   Add("Encajando todo…","Fitting everything…","Encaixando tudo…","Emboîtant tout…","拼合一切…");
   Add("Puliendo los bordes…","Polishing the edges…","Polindo as bordas…","Polissant les bords…","抛光边缘…");
   Add("Atornillando con cuidado…","Screwing carefully…","Aparafusando com cuidado…","Vissant avec soin…","小心拧紧…");
   Add("Probando el encastre…","Testing the fit…","Testando o encaixe…","Testant l'ajustement…","测试配合…");
   Add("Ordenando las piezas…","Sorting the pieces…","Ordenando as peças…","Triant les pièces…","整理部件…");
   Add("Dando los últimos toques…","Adding the final touches…","Dando os últimos retoques…","Ajoutant les dernières touches…","最后修饰…");
   Add("Guardándolo en su lugar…","Putting it in place…","Guardando no lugar…","Le mettant en place…","放到位…");
   Add("Acomodando todo…","Arranging everything…","Arrumando tudo…","Rangeant tout…","整理一切…");
   Add("Dejándolo listo…","Getting it ready…","Deixando pronto…","Le préparant…","准备好…");
   Add("Cerrando la caja…","Closing the box…","Fechando a caixa…","Fermant la boîte…","关上盒子…");
   Add("Etiquetando todo…","Labeling everything…","Etiquetando tudo…","Étiquetant tout…","贴标签…");
   Add("Acomodando el estante…","Arranging the shelf…","Arrumando a prateleira…","Rangeant l'étagère…","整理架子…");
   Add("Limpiando la mesa…","Cleaning the table…","Limpando a mesa…","Nettoyant la table…","清理桌子…");
   Add("Dejándolo a mano…","Keeping it handy…","Deixando à mão…","Le gardant à portée de main…","放在手边…");
   Add("Revisando que quedó bien…","Checking it turned out well…","Conferindo se ficou bom…","Vérifiant que c'est bien…","检查是否完好…");
   Add("Último vistazo…","Last look…","Última olhada…","Dernier coup d'œil…","最后看一眼…");
   Add("Casi listo…","Almost ready…","Quase pronto…","Presque prêt…","快好了…");
   Add("Probando que funcione…","Testing it works…","Testando se funciona…","Testant que ça marche…","测试是否工作…");
   Add("Mirando los detalles…","Checking the details…","Olhando os detalhes…","Regardant les détails…","查看细节…");
   Add("Buscando fallas…","Looking for flaws…","Procurando falhas…","Cherchant les défauts…","寻找瑕疵…");
   Add("Ajustando lo último…","Adjusting the last bit…","Ajustando o último…","Ajustant le dernier détail…","调整最后一点…");
   Add("Sacando una foto…","Taking a photo…","Tirando uma foto…","Prenant une photo…","拍张照片…");
   Add("Está en los archivos del juego: no se desactiva desde acá", "It is in the game files: it cannot be disabled from here", "Está nos arquivos do jogo: não se desativa daqui", "Il est dans les fichiers du jeu : impossible de le désactiver d'ici", "它在游戏文件中：无法从这里禁用");
   Add("Nada por acá todavía", "Nothing here yet", "Nada por aqui ainda", "Rien ici pour l'instant", "这里还什么都没有");
   Add("Elegí la carpeta del runner para ver los mods instalados.", "Choose the runner folder to see the installed mods.", "Escolha a pasta do runner para ver os mods instalados.", "Choisissez le dossier du runner pour voir les mods installés.", "选择运行器文件夹以查看已安装模组。");
   Add("Arrastrá tu primer mod en Inicio y va a aparecer acá, con su miniatura y su interruptor.", "Drag your first mod on Home and it will appear here, with its thumbnail and its switch.", "Arraste seu primeiro mod em Início e ele aparecerá aqui, com sua miniatura e seu interruptor.", "Glissez votre premier mod sur Accueil et il apparaîtra ici, avec sa miniature et son interrupteur.", "把第一个模组拖到主页，它会显示在这里，带缩略图和开关。");
   Add("Ningún mod coincide con el filtro.", "No mod matches the filter.", "Nenhum mod coincide com o filtro.", "Aucun mod ne correspond au filtre.", "没有模组符合筛选条件。");
   Add("Todavía no hay mods instalados en este runner.", "There are no mods installed in this runner yet.", "Ainda não há mods instalados neste runner.", "Il n'y a encore aucun mod installé dans ce runner.", "此运行器中尚无已安装模组。");
   Add("En el juego", "In the game", "No jogo", "Dans le jeu", "在游戏中");
   Add("En los archivos del juego", "In the game files", "Nos arquivos do jogo", "Dans les fichiers du jeu", "在游戏文件中");
   Add("Fuera de Focus VI", "Outside Focus VI", "Fora do Focus VI", "Hors Focus VI", "Focus VI 之外");
   Add("Activo", "Active", "Ativo", "Actif", "已启用");
   Add("Desactivado", "Disabled", "Desativado", "Désactivé", "已禁用");
   Add("según su manifiesto", "per its manifest", "segundo seu manifesto", "selon son manifeste", "根据其清单");
   Add("registro vicerpf", "vicerpf registry", "registro vicerpf", "registre vicerpf", "vicerpf 注册表");
   Add("Confirmar borrado", "Confirm deletion", "Confirmar exclusão", "Confirmer la suppression", "确认删除");
   Add("Elegí la carpeta del runner primero.", "Choose the runner folder first.", "Escolha a pasta do runner primeiro.", "Choisissez d'abord le dossier du runner.", "请先选择运行器文件夹。");
   Add("Los que están en los archivos del juego no se desactivan desde acá.", "Those in the game files cannot be disabled from here.", "Os que estão nos arquivos do jogo não se desativam daqui.", "Ceux qui sont dans les fichiers du jeu ne se désactivent pas d'ici.", "游戏文件中的模组无法从这里禁用。");
   Add("Elegí el auto a reemplazar", "Choose the car to replace", "Escolha o carro a substituir", "Choisissez la voiture à remplacer", "选择要替换的车辆");
   Add("Elegí el donante", "Choose the donor", "Escolha o doador", "Choisissez le donneur", "选择供体");
   Add("R E E M P L A Z O", "R E P L A C E", "S U B S T I T U I Ç Ã O", "R E M P L A C E M E N T", "替 换");
   Add("D O N A N T E", "D O N O R", "D O A D O R", "D O N N E U R", "供 体");
   Add("¿Qué auto del juego querés reemplazar?", "Which game car do you want to replace?", "Qual carro do jogo você quer substituir?", "Quelle voiture du jeu voulez-vous remplacer ?", "你想替换游戏中的哪辆车？");
   Add("¿Qué auto hace de donante?", "Which car acts as donor?", "Qual carro faz de doador?", "Quelle voiture sert de donneur ?", "哪辆车作为供体？");
   Add("Se verá en lugar del auto elegido; desactivándolo vuelve el original. Fotos de Menyoo de tu runner.", "It will be seen instead of the chosen car; disabling it brings the original back. Menyoo photos from your runner.", "Será visto no lugar do carro escolhido; desativando volta o original. Fotos do Menyoo do seu runner.", "Elle sera vue à la place de la voiture choisie ; la désactiver ramène l'originale. Photos Menyoo de votre runner.", "它会代替所选车辆显示；禁用后恢复原车。照片来自你运行器中的 Menyoo。");
   Add("El donante aporta tamaño y comportamiento; addon sin tocar el original. Fotos de Menyoo de tu runner.", "The donor provides size and behavior; addon without touching the original. Menyoo photos from your runner.", "O doador aporta tamanho e comportamento; addon sem tocar o original. Fotos do Menyoo do seu runner.", "Le donneur apporte taille et comportement ; addon sans toucher à l'originale. Photos Menyoo de votre runner.", "供体提供尺寸和行为；addon 不触碰原车。照片来自你运行器中的 Menyoo。");
   Add("Buscar auto…", "Search car…", "Buscar carro…", "Rechercher une voiture…", "搜索车辆…");
   Add("Ningún auto coincide con la búsqueda.", "No car matches the search.", "Nenhum carro coincide com a busca.", "Aucune voiture ne correspond à la recherche.", "没有车辆符合搜索。");
   Add("SUGERIDO", "SUGGESTED", "SUGERIDO", "SUGGÉRÉ", "推荐");
   Add("sin foto local del auto", "no local photo of the car", "sem foto local do carro", "pas de photo locale de la voiture", "没有该车的本地照片");
   Add("vehículos", "vehicles", "veículos", "véhicules", "辆车");
   Add("con foto Menyoo", "with Menyoo photo", "com foto Menyoo", "avec photo Menyoo", "带 Menyoo 照片");
   Add("Compactos", "Compacts", "Compactos", "Compactes", "紧凑型");
   Add("Sedanes", "Sedans", "Sedãs", "Berlines", "轿车");
   Add("SUV", "SUV", "SUV", "SUV", "SUV");
   Add("Camionetas", "Pickups", "Picapes", "Pick-ups", "皮卡");
   Add("Todoterreno", "Off-road", "Off-road", "Tout-terrain", "越野");
   Add("Deportivos", "Sports cars", "Esportivos", "Sportives", "跑车");
   Add("Superdeportivos", "Supercars", "Superesportivos", "Supercars", "超级跑车");
   Add("Muscle", "Muscle", "Muscle", "Muscle", "肌肉车");
   Add("Clásicos", "Classics", "Clássicos", "Classiques", "经典车");
   Add("Motos", "Motorcycles", "Motos", "Motos", "摩托车");
   Add("Vans", "Vans", "Vans", "Vans", "厢式车");
   Add("Camiones", "Trucks", "Caminhões", "Camions", "卡车");
   Add("Buses", "Buses", "Ônibus", "Bus", "巴士");
   Add("Especiales", "Special", "Especiais", "Spéciales", "特殊车辆");
   Add("Compacto", "Compact", "Compacto", "Compacte", "紧凑型");
   Add("Sedán", "Sedan", "Sedã", "Berline", "轿车");
   Add("Camioneta", "Pickup", "Picape", "Pick-up", "皮卡");
   Add("Deportivo", "Sports car", "Esportivo", "Sportive", "跑车");
   Add("Superdeportivo", "Supercar", "Superesportivo", "Supercar", "超级跑车");
   Add("Clásico", "Classic", "Clássico", "Classique", "经典车");
   Add("Moto", "Motorcycle", "Moto", "Moto", "摩托车");
   Add("Van", "Van", "Van", "Van", "厢式车");
   Add("Camión", "Truck", "Caminhão", "Camion", "卡车");
   Add("Bus", "Bus", "Ônibus", "Bus", "巴士");
   Add("Especial", "Special", "Especial", "Spéciale", "特殊");
   Add("Compacto chico · GTA VI", "Small compact · GTA VI", "Compacto pequeno · GTA VI", "Petite compacte · GTA VI", "小型紧凑型 · GTA VI");
   Add("Compact · GTA VI", "Compact · GTA VI", "Compacto · GTA VI", "Compacte · GTA VI", "紧凑型 · GTA VI");
   Add("Compacto · GTA VI", "Compact · GTA VI", "Compacto · GTA VI", "Compacte · GTA VI", "紧凑型 · GTA VI");
   Add("Sedán · GTA VI", "Sedan · GTA VI", "Sedã · GTA VI", "Berline · GTA VI", "轿车 · GTA VI");
   Add("Sedán deportivo · GTA VI", "Sport sedan · GTA VI", "Sedã esportivo · GTA VI", "Berline sportive · GTA VI", "运动轿车 · GTA VI");
   Add("Sedán grande · GTA VI", "Large sedan · GTA VI", "Sedã grande · GTA VI", "Grande berline · GTA VI", "大型轿车 · GTA VI");
   Add("Todoterreno chico · GTA VI", "Small off-roader · GTA VI", "Off-road pequeno · GTA VI", "Petit tout-terrain · GTA VI", "小型越野车 · GTA VI");
   Add("Sedán coupé · GTA VI", "Coupe sedan · GTA VI", "Sedã cupê · GTA VI", "Berline coupé · GTA VI", "轿跑车 · GTA VI");
   Add("Sedán premium · GTA VI", "Premium sedan · GTA VI", "Sedã premium · GTA VI", "Berline premium · GTA VI", "豪华轿车 · GTA VI");
   Add("Sedán muscle · GTA VI", "Muscle sedan · GTA VI", "Sedã muscle · GTA VI", "Berline muscle · GTA VI", "肌肉轿车 · GTA VI");
   Add("Muscle · GTA VI", "Muscle · GTA VI", "Muscle · GTA VI", "Muscle · GTA VI", "肌肉车 · GTA VI");
   Add("Deportivo japonés · GTA VI", "Japanese sports car · GTA VI", "Esportivo japonês · GTA VI", "Sportive japonaise · GTA VI", "日本跑车 · GTA VI");
   Add("Deportivo · GTA VI", "Sports car · GTA VI", "Esportivo · GTA VI", "Sportive · GTA VI", "跑车 · GTA VI");
   Add("Superdeportivo · GTA VI", "Supercar · GTA VI", "Superesportivo · GTA VI", "Supercar · GTA VI", "超级跑车 · GTA VI");
   Add("Se sugiere por tamaño y tipo de carrocería.", "Suggested by size and body type.", "Sugerido por tamanho e tipo de carroceria.", "Suggéré par la taille et le type de carrosserie.", "根据尺寸和车身类型建议。");
   Add("Hatch chico: donante compacto de tamaño parecido.", "Small hatch: compact donor of similar size.", "Hatch pequeno: doador compacto de tamanho parecido.", "Petite hatch : donneur compact de taille similaire.", "小型两厢：尺寸相近的紧凑型供体。");
   Add("Sedán mediano: donante sedán de ejes parecidos.", "Mid-size sedan: sedan donor with similar wheelbase.", "Sedã médio: doador sedã de eixos parecidos.", "Berline moyenne : donneur berline d'empattement similaire.", "中型轿车：轴距相近的轿车供体。");
   Add("Hatch mediano: ejes y carrocería parecidos.", "Mid-size hatch: similar wheelbase and body.", "Hatch médio: eixos e carroceria parecidos.", "Hatch moyenne : empattement et carrosserie similaires.", "中型两厢：轴距和车身相近。");
   Add("Elegido por tamaño y tipo de carrocería; podés cambiarlo.", "Chosen by size and body type; you can change it.", "Escolhido por tamanho e tipo de carroceria; você pode alterá-lo.", "Choisi par la taille et le type de carrosserie ; vous pouvez le changer.", "根据尺寸和车身类型选择；你可以更改。");
   Add("blista2 / akane (hatch chico ~3,7-4,0 m)", "blista2 / akane (small hatch ~3.7-4.0 m)", "blista2 / akane (hatch pequeno ~3,7-4,0 m)", "blista2 / akane (petite hatch ~3,7-4,0 m)", "blista2 / akane（小型两厢 ~3.7-4.0 米）");
   Add("tailgater2 (ejes 2,616 m)", "tailgater2 (wheelbase 2.616 m)", "tailgater2 (eixos 2,616 m)", "tailgater2 (empattement 2,616 m)", "tailgater2（轴距 2.616 米）");
   Add("akane / bandito (chico)", "akane / bandito (small)", "akane / bandito (pequeno)", "akane / bandito (petit)", "akane / bandito（小型）");
   Add("sultan / tailgater2 (sedán)", "sultan / tailgater2 (sedan)", "sultan / tailgater2 (sedã)", "sultan / tailgater2 (berline)", "sultan / tailgater2（轿车）");
   Add("elegí por tamaño: chico akane, sedán tailgater2/sultan, grande stanier", "choose by size: small akane, sedan tailgater2/sultan, large stanier", "escolha por tamanho: pequeno akane, sedã tailgater2/sultan, grande stanier", "choisissez par taille : petit akane, berline tailgater2/sultan, grand stanier", "按尺寸选择：小型 akane、轿车 tailgater2/sultan、大型 stanier");
   Add("G U Í A", "G U I D E", "G U I A", "G U I D E", "指 南");
   Add("Cómo se usa, en cuatro pasos — sin vueltas y sin humo.", "How to use it, in four steps — no detours and no smoke.", "Como usar, em quatro passos — sem voltas e sem fumaça.", "Comment l'utiliser, en quatre étapes — sans détours et sans fumée.", "如何使用，分四步——不绕弯子，不夸大。");
   Add("4 pasos", "4 steps", "4 passos", "4 étapes", "4 步");
   Add("I N I C I O", "H O M E", "I N Í C I O", "A C C U E I L", "主 页");
   Add("V I S T A   P R E V I A", "P R E V I E W", "P R É - V I S U A L I Z A Ç Ã O", "A P E R Ç U", "预 览");
   Add("I N S T A L A C I Ó N", "I N S T A L L", "I N S T A L A Ç Ã O", "I N S T A L L A T I O N", "安 装");
   Add("Arrastrá tu mod", "Drag your mod", "Arraste seu mod", "Glissez votre mod", "拖入你的模组");
   Add("Mirá la vista previa", "Look at the preview", "Veja a pré-visualização", "Regardez l'aperçu", "查看预览");
   Add("Mirá la vista previa 3D", "Look at the 3D preview", "Veja a pré-visualização 3D", "Regardez l'aperçu 3D", "查看 3D 预览");
   Add("Elegí cómo entra", "Choose how it goes in", "Escolha como entra", "Choisissez comment il entre", "选择它的安装方式");
   Add("Controlá tu biblioteca", "Control your library", "Controle sua biblioteca", "Contrôlez votre bibliothèque", "管理你的模组库");
   Add("Soltá el archivo o la carpeta en Inicio: vehículos, ropa/peds, mapas, vinilos o paquetes GTA VI. El juego y la categoría se detectan solos — San Andreas, IV, V, VI, Assetto Corsa, BeamNG o modelos 3D — y el isologo activo respira mientras los demás se apagan.", "Drop the file or folder on Home: vehicles, clothing/peds, maps, vinyls or GTA VI packages. The game and category are detected automatically — San Andreas, IV, V, VI, Assetto Corsa, BeamNG or 3D models — and the active logo breathes while the others dim.", "Solte o arquivo ou a pasta em Início: veículos, roupas/peds, mapas, vinilos ou pacotes GTA VI. O jogo e a categoria são detectados automaticamente — San Andreas, IV, V, VI, Assetto Corsa, BeamNG ou modelos 3D — e o logotipo ativo respira enquanto os demais se apagam.", "Déposez le fichier ou le dossier sur Accueil : véhicules, vêtements/peds, cartes, vinyles ou paquets GTA VI. Le jeu et la catégorie sont détectés automatiquement — San Andreas, IV, V, VI, Assetto Corsa, BeamNG ou modèles 3D — et le logo actif respire pendant que les autres s'éteignent.", "把文件或文件夹拖到主页：车辆、服装/ped、地图、贴纸或 GTA VI 包。游戏和类别会自动识别——San Andreas、IV、V、VI、Assetto Corsa、BeamNG 或 3D 模型——当前标志会呼吸，其他的会变暗。");
   Add("Soltá el archivo o la carpeta en Inicio. El juego se detecta solo — San Andreas, IV, V, VI, Assetto Corsa, BeamNG o modelos 3D — y el isologo activo respira mientras los demás se apagan.", "Drop the file or folder on Home. The game is detected automatically — San Andreas, IV, V, VI, Assetto Corsa, BeamNG or 3D models — and the active logo breathes while the others dim.", "Solte o arquivo ou a pasta em Início. O jogo é detectado automaticamente — San Andreas, IV, V, VI, Assetto Corsa, BeamNG ou modelos 3D — e o logotipo ativo respira enquanto os demais se apagam.", "Déposez le fichier ou le dossier sur Accueil. Le jeu est détecté automatiquement — San Andreas, IV, V, VI, Assetto Corsa, BeamNG ou modèles 3D — et le logo actif respire pendant que les autres s'éteignent.", "把文件或文件夹拖到主页。游戏会自动识别——San Andreas、IV、V、VI、Assetto Corsa、BeamNG 或 3D 模型——当前标志会呼吸，其他的会变暗。");
   Add("Vehículos: preview 3D desde el archivo, con texturas; arrastrá para rotar, rueda para zoom casi infinito, ruedita para mover la cámara, doble clic resetea y Exterior/Interior muestra el habitáculo si existe. Ropa: foto o textura real de la prenda. Vinilo: el sticker grande, sin auto. Mapa: foto del mod o su modelo principal, aclarado como tal.", "Vehicles: 3D preview from the file, with textures; drag to rotate, wheel for near-infinite zoom, middle button to move the camera, double-click resets and Exterior/Interior shows the cabin if it exists. Clothing: real photo or texture of the garment. Vinyl: the big sticker, no car. Map: photo of the mod or its main model, labeled as such.", "Veículos: pré-visualização 3D a partir do arquivo, com texturas; arraste para girar, roda para zoom quase infinito, botão do meio para mover a câmera, clique duplo redefine e Exterior/Interior mostra a cabine se existir. Roupas: foto ou textura real da peça. Vinil: o adesivo grande, sem carro. Mapa: foto do mod ou seu modelo principal, esclarecido como tal.", "Véhicules : aperçu 3D depuis le fichier, avec textures ; glissez pour pivoter, molette pour un zoom quasi infini, bouton du milieu pour déplacer la caméra, double-clic réinitialise et Extérieur/Intérieur montre l'habitacle s'il existe. Vêtements : photo ou texture réelle du vêtement. Vinyle : le grand autocollant, sans voiture. Carte : photo du mod ou son modèle principal, indiqué comme tel.", "车辆：根据文件生成带纹理的 3D 预览；拖动旋转、滚轮近乎无限缩放、中键移动相机、双击重置，外部/内部可显示车厢（如果存在）。服装：衣物的真实照片或纹理。贴纸：大贴纸本身，不带车辆。地图：模组照片或其主模型，并会明确标注。");
   Add("La preview se genera desde el archivo, con sus texturas. Arrastrá para rotar, rueda para un zoom casi infinito, botón de la ruedita para mover la cámara y doble clic para resetear. Exterior/Interior muestra el habitáculo si el modelo lo trae; si no, te lo dice.", "The preview is generated from the file, with its textures. Drag to rotate, wheel for near-infinite zoom, middle button to move the camera and double-click to reset. Exterior/Interior shows the cabin if the model has one; if not, it tells you.", "A pré-visualização é gerada a partir do arquivo, com suas texturas. Arraste para girar, roda para um zoom quase infinito, botão do meio para mover a câmera e clique duplo para redefinir. Exterior/Interior mostra a cabine se o modelo a trouxer; se não, ele avisa.", "L'aperçu est généré depuis le fichier, avec ses textures. Glissez pour pivoter, molette pour un zoom quasi infini, bouton du milieu pour déplacer la caméra et double-clic pour réinitialiser. Extérieur/Intérieur montre l'habitacle si le modèle en a un ; sinon, il vous le dit.", "预览根据文件及其纹理生成。拖动旋转、滚轮近乎无限缩放、中键移动相机、双击重置。外部/内部会显示车厢（如果模型有）；如果没有，会明确说明。");
   Add("Vehículo addon: auto nuevo, sin tráfico, spawn con trainer por nombre/hash. Reemplazo: sin trainer, aparece en el tráfico. Ropa GTA V: ped addon con nombre propio. Mapa GTA V: lugar addon en el punto que confirmás. Vinilo/paquete GTA VI: se instala como paquete. El selector de donante trae el catálogo terrestre del juego, filtros por tipo y foto real de Menyoo cuando existe.", "Vehicle addon: new car, no traffic, spawn with a trainer by name/hash. Replace: no trainer, appears in traffic. GTA V clothing: ped addon with its own name. GTA V map: addon place at the point you confirm. GTA VI vinyl/package: installed as a package. The donor picker brings the game's land catalog, filters by type and a real Menyoo photo when one exists.", "Veículo addon: carro novo, sem tráfego, spawn com trainer por nome/hash. Substituição: sem trainer, aparece no tráfego. Roupa GTA V: ped addon com nome próprio. Mapa GTA V: lugar addon no ponto que você confirma. Vinil/pacote GTA VI: instala-se como pacote. O seletor de doador traz o catálogo terrestre do jogo, filtros por tipo e foto real do Menyoo quando existe.", "Véhicule addon : nouvelle voiture, pas de circulation, spawn avec un trainer par nom/hash. Remplacement : sans trainer, apparaît dans la circulation. Vêtements GTA V : ped addon avec son propre nom. Carte GTA V : lieu addon au point que vous confirmez. Vinyle/paquet GTA VI : installé comme paquet. Le sélecteur de donneur apporte le catalogue terrestre du jeu, des filtres par type et une vraie photo Menyoo quand elle existe.", "车辆 addon：新车，不出现在交通中，用修改器按名称/哈希生成。替换：无需修改器，出现在交通中。GTA V 服装：带独立名称的 ped addon。GTA V 地图：在你确认的位置生成 addon 地点。GTA VI 贴纸/包：作为包安装。供体选择器包含游戏的陆地车辆目录、按类型筛选，以及存在时的 Menyoo 真实照片。");
   Add("Addon: auto nuevo, no toca el original ni aparece en el tráfico: se spawnea con trainer (Menyoo/Kerosene) por nombre o hash, sin pestaña propia. Reemplazar: sin trainer, aparece en el tráfico.", "Addon: new car, does not touch the original nor appear in traffic: spawn it with a trainer (Menyoo/Kerosene) by name or hash, with no tab of its own. Replace: no trainer, appears in traffic.", "Addon: carro novo, não toca o original nem aparece no tráfego: spawn com trainer (Menyoo/Kerosene) por nome ou hash, sem aba própria. Substituir: sem trainer, aparece no tráfego.", "Addon : nouvelle voiture, ne touche pas à l'originale et n'apparaît pas dans la circulation : spawn avec un trainer (Menyoo/Kerosene) par nom ou hash, sans onglet propre. Remplacer : sans trainer, apparaît dans la circulation.", "Addon：新车，不触碰原车，也不出现在交通中：用修改器（Menyoo/Kerosene）按名称或哈希生成，没有专属标签页。替换：无需修改器，出现在交通中。");
   Add("En Mods instalados filtrás por Vehículos, Ropa, Mapas, Vinilos u Otros, buscás por nombre y activás/desactivás cada mod loose o toda la categoría. Los que están dentro de los archivos del juego se muestran sin interruptor: desde acá no se pueden desactivar. Las pruebas temporales no se listan como mods.", "In Installed mods you filter by Vehicles, Clothing, Maps, Vinyls or Others, search by name and enable/disable each loose mod or the whole category. Those inside the game files are shown without a switch: they cannot be disabled from here. Temporary tests are not listed as mods.", "Em Mods instalados você filtra por Veículos, Roupas, Mapas, Vinilos ou Outros, busca por nome e ativa/desativa cada mod loose ou toda a categoria. Os que estão dentro dos arquivos do jogo são mostrados sem interruptor: daqui não podem ser desativados. Os testes temporários não são listados como mods.", "Dans Mods installés, vous filtrez par Véhicules, Vêtements, Cartes, Vinyles ou Autres, recherchez par nom et activez/désactivez chaque mod loose ou toute la catégorie. Ceux qui sont dans les fichiers du jeu s'affichent sans interrupteur : impossible de les désactiver d'ici. Les tests temporaires ne sont pas listés comme mods.", "在“已安装模组”中，你可以按车辆、服装、地图、贴纸或其他筛选、按名称搜索，并启用/禁用每个 loose 模组或整个类别。位于游戏文件中的模组不显示开关：无法从这里禁用。临时测试不会列为模组。");
   Add("En Mods instalados activás o desactivás cada mod loose, o toda una categoría — Vehículos, Ropa, Mapas, Vinilos, Otros — con su miniatura y botón para abrir su carpeta. Los que están dentro de los archivos del juego se muestran sin interruptor: desde acá no se pueden desactivar.", "In Installed mods you enable or disable each loose mod, or a whole category — Vehicles, Clothing, Maps, Vinyls, Others — with its thumbnail and a button to open its folder. Those inside the game files are shown without a switch: they cannot be disabled from here.", "Em Mods instalados você ativa ou desativa cada mod loose, ou toda uma categoria — Veículos, Roupas, Mapas, Vinilos, Outros — com sua miniatura e botão para abrir sua pasta. Os que estão dentro dos arquivos do jogo são mostrados sem interruptor: daqui não podem ser desativados.", "Dans Mods installés, vous activez ou désactivez chaque mod loose, ou toute une catégorie — Véhicules, Vêtements, Cartes, Vinyles, Autres — avec sa miniature et un bouton pour ouvrir son dossier. Ceux qui sont dans les fichiers du jeu s'affichent sans interrupteur : impossible de les désactiver d'ici.", "在“已安装模组”中，你可以启用或禁用每个 loose 模组，或整个类别——车辆、服装、地图、贴纸、其他——并带有缩略图和打开文件夹的按钮。位于游戏文件中的模组不显示开关：无法从这里禁用。");
   Add("Para cualquier runner", "For any runner", "Para qualquer runner", "Pour n'importe quel runner", "适用于任何运行器");
   Add("Lo que hace — y lo que no", "What it does — and what it does not", "O que faz — e o que não faz", "Ce qu'il fait — et ce qu'il ne fait pas", "它能做什么——以及不能做什么");
   Add("S I N   H U M O", "N O   S M O K E", "S E M   F U M A Ç A", "S A N S   F U M É E", "不 夸 大");
   Add("Clancy, Victory, Vodka o el que uses. La primera vez elegís idioma con la banderita y el programa te guía: si no detecta el runner lo elegís a mano, chequea el loader loose y, con tu permiso, lo instala antes de usar (sin tocar tus archivos originales). La banderita de la sidebar cambia el idioma cuando quieras; ahí también ves runner, trainer y loader.", "Clancy, VIctory, Vodka, LMB or whichever you use. The first time you choose the language with the little flag and the program guides you: if it does not detect the runner you choose it manually, it checks the loose loader and, with your permission, installs it before use (without touching tus archivos originales). The sidebar flag changes the language whenever you want; there you also see runner, trainer and loader.", "Clancy, Victory, Vodka ou o que você usar. Na primeira vez você escolhe o idioma com a bandeirinha e o programa guia você: se não detectar o runner, você o escolhe manualmente, ele verifica o loader loose e, com sua permissão, o instala antes de usar (sem tocar tus archivos originales). A bandeirinha da barra lateral muda o idioma quando quiser; ali você também vê runner, trainer e loader.", "Clancy, Victory, Vodka ou celui que vous utilisez. La première fois, vous choisissez la langue avec le petit drapeau et le programme vous guide : s'il ne détecte pas le runner, vous le choisissez à la main, il vérifie le loader loose et, avec votre permission, l'installe avant usage (sans toucher tus archivos originales). Le petit drapeau de la barre latérale change la langue quand vous voulez ; là, vous voyez aussi runner, trainer et loader.", "Clancy、Victory、Vodka 或你使用的任何运行器。首次使用时，用小旗帜选择语言，程序会引导你：如果没有检测到运行器，你可以手动选择；它会检查 loose 加载器，并在你许可后于使用前安装（不触碰 tus archivos originales）。侧边栏的小旗帜可随时更改语言；那里也能看到运行器、修改器和加载器。");
   Add("Clancy, Victory, Vodka o el que uses. La primera vez el programa te guía: si no detecta el runner lo elegís a mano, chequea el loader loose y, con tu permiso, lo instala antes de usar (sin tocar tus archivos originales). En la sidebar ves runner, trainer y loader detectados.", "Clancy, VIctory, Vodka, LMB or whichever you use. The first time the program guides you: if it does not detect the runner you choose it manually, it checks the loose loader and, with your permission, installs it before use (without touching tus archivos originales). In the sidebar you see the detected runner, trainer and loader.", "Clancy, Victory, Vodka ou o que você usar. Na primeira vez o programa guia você: se não detectar o runner, você o escolhe manualmente, ele verifica o loader loose e, com sua permissão, o instala antes de usar (sem tocar tus archivos originales). Na barra lateral você vê runner, trainer e loader detectados.", "Clancy, Victory, Vodka ou celui que vous utilisez. La première fois, le programme vous guide : s'il ne détecte pas le runner, vous le choisissez à la main, il vérifie le loader loose et, avec votre permission, l'installe avant usage (sans toucher tus archivos originales). Dans la barre latérale, vous voyez le runner, le trainer et le loader détectés.", "Clancy、Victory、Vodka 或你使用的任何运行器。首次使用时程序会引导你：如果没有检测到运行器，你可以手动选择；它会检查 loose 加载器，并在你许可后于使用前安装（不触碰 tus archivos originales）。侧边栏会显示检测到的运行器、修改器和加载器。");
   Add("Convierte e instala solo, sin Vice City Studio manual. Honesto: una textura de ropa suelta sin estructura de ped no alcanza; un vinilo suelto sin slot/paquete tampoco; un mapa GTA V necesita confirmar el punto; Assetto .kn5 encriptado por CSP no se lee; algunos GTA V muy pesados superan el límite de geometría. Si algo falla, el informe dice qué pasó y no se afirma que quedó instalado.", "It converts and installs by itself, with no manual Vice City Studio. Honest: a loose clothing texture without ped structure is not enough; neither is a loose vinyl without a slot/package; a GTA V map needs the point confirmed; a CSP-encrypted Assetto .kn5 cannot be read; some very heavy GTA V mods exceed the geometry limit. If something fails, the report says what happened and it is not claimed to be installed.", "Converte e instala sozinho, sem Vice City Studio manual. Honesto: uma textura de roupa solta sem estrutura de ped não basta; um vinil solto sem slot/pacote também não; um mapa GTA V precisa confirmar o ponto; Assetto .kn5 criptografado por CSP não se lê; alguns GTA V muito pesados superam o limite de geometria. Se algo falhar, o relatório diz o que aconteceu e não se afirma que ficou instalado.", "Il convertit et installe tout seul, sans Vice City Studio manuel. Honnête : une texture de vêtement seule sans structure de ped ne suffit pas ; un vinyle seul sans slot/paquet non plus ; une carte GTA V exige de confirmer le point ; un .kn5 Assetto chiffré par CSP ne se lit pas ; certains GTA V très lourds dépassent la limite de géométrie. Si quelque chose échoue, le rapport dit ce qui s'est passé et on n'affirme pas qu'il est installé.", "它会自动转换和安装，无需手动使用 Vice City Studio。诚实说明：没有 ped 结构的单独服装纹理不够；没有槽位/包的单独贴纸也不够；GTA V 地图需要确认位置点；CSP 加密的 Assetto .kn5 无法读取；一些非常重的 GTA V 模组会超过几何限制。如果出现问题，报告会说明发生了什么，不会声称已安装。");
   Add("Los .zft de GTA VI se instalan loose en segundos. Los demás modelos se convierten a .zft e instalan solos, sin paso manual en Vice City Studio; el addon puede tardar minutos al registrarse. Ropa y Mapas hoy se detectan y categorizan; su instalación todavía no está soportada.", "GTA VI .zft files install loose in seconds. Other models are converted to .zft and installed by themselves, with no manual step in Vice City Studio; the addon can take minutes to register. Clothing and Maps are detected and categorized today; installing them is not supported yet.", "Os .zft de GTA VI instalam-se loose em segundos. Os demais modelos convertem-se para .zft e instalam-se sozinhos, sem etapa manual no Vice City Studio; o addon pode demorar minutos ao registrar-se. Roupas e Mapas hoje são detectados e categorizados; sua instalação ainda não é suportada.", "Les .zft de GTA VI s'installent en loose en quelques secondes. Les autres modèles sont convertis en .zft et installés tout seuls, sans étape manuelle dans Vice City Studio ; l'addon peut prendre des minutes à s'enregistrer. Vêtements et Cartes sont aujourd'hui détectés et catégorisés ; leur installation n'est pas encore prise en charge.", "GTA VI 的 .zft 文件可在数秒内以 loose 方式安装。其他模型会转换为 .zft 并自动安装，无需在 Vice City Studio 中手动操作；addon 注册可能需要几分钟。目前服装和地图可被检测和分类；尚不支持安装。");
   Add("Versión 1.6.2  ·  para cualquier runner de GTA VI", "Version 1.6.2  ·  for any GTA VI runner", "Versão 1.6.2  ·  para qualquer runner de GTA VI", "Version 1.6.2  ·  pour n'importe quel runner GTA VI", "版本 1.6.2  ·  适用于任何 GTA VI 运行器");
   Add("Versión 1.6.3  ·  para cualquier runner de GTA VI", "Version 1.6.3  ·  for any GTA VI runner", "Versão 1.6.3  ·  para qualquer runner de GTA VI", "Version 1.6.3  ·  pour n'importe quel runner GTA VI", "版本 1.6.3  ·  适用于任何 GTA VI 运行器");
   Add("I N S T A L A C I Ó N   C O M P L E T A", "I N S T A L L   C O M P L E T E", "I N S T A L A Ç Ã O   C O N C L U Í D A", "I N S T A L L A T I O N   T E R M I N É E", "安 装 完 成");
   Add("R E V I S Á   E L   D E T A L L E", "C H E C K   T H E   D E T A I L S", "V E J A   O   D E T A L H E", "V O I R   L E   D É T A I L", "查 看 详 情");
   Add("Instalado y verificado", "Installed and verified", "Instalado e verificado", "Installé et vérifié", "已安装并验证");
   Add("No se instaló", "Not installed", "Não instalado", "Non installé", "未安装");
   Add("Ya aparece en Mods instalados", "It now appears in Installed mods", "Já aparece em Mods instalados", "Il apparaît maintenant dans Mods installés", "它现在会出现在已安装模组中");
   Add("Nombre en el trainer", "Trainer name", "Nome no trainer", "Nom dans le trainer", "修改器中的名称");

  Add("Versi\u00f3n 1.6.10  \u00b7  para cualquier runner de GTA VI", "Version 1.6.10  \u00b7  for any GTA VI runner", "Vers\u00e3o 1.6.10  \u00b7  para qualquer runner de GTA VI", "Version 1.6.10  \u00b7  pour n'importe quel runner GTA VI", "\u7248\u672c 1.6.10  \u00b7  \u9002\u7528\u4e8e\u4efb\u4f55 GTA VI runner");
  Add("Ya est\u00e1 instalado", "Already installed", "J\u00e1 est\u00e1 instalado", "D\u00e9j\u00e0 install\u00e9", "\u5df2\u5b89\u88c5");
  Add("M O D   Y A   I N S T A L A D O", "M O D   A L R E A D Y   I N S T A L L E D", "M O D   J\u00c1   I N S T A L A D O", "M O D   D\u00c9 J \u00c0   I N S T A L L \u00c9", "\u6a21\u7ec4\u5df2\u5b89\u88c5");
  Add("Este modelo ya est\u00e1 en tu runner. Si reinstal\u00e1s, se reemplaza esa instalaci\u00f3n; no se tocan tus otros mods.", "This model is already in your runner. Reinstalling replaces that installation; your other mods are not touched.", "Este modelo j\u00e1 est\u00e1 no seu runner. Reinstalar substitui essa instala\u00e7\u00e3o; seus outros mods n\u00e3o s\u00e3o tocados.", "Ce mod\u00e8le est d\u00e9j\u00e0 dans votre runner. La r\u00e9installation remplace cette installation ; vos autres mods ne sont pas touch\u00e9s.", "\u6b64\u6a21\u578b\u5df2\u5728\u4f60\u7684 runner \u4e2d\u3002\u91cd\u65b0\u5b89\u88c5\u4f1a\u66ff\u6362\u8be5\u5b89\u88c5\uff0c\u4e0d\u4f1a\u5f71\u54cd\u5176\u4ed6\u6a21\u7ec4\u3002");
  Add("Modelo", "Model", "Modelo", "Mod\u00e8le", "\u6a21\u578b");
  Add("Estado actual", "Current status", "Estado atual", "\u00c9tat actuel", "\u5f53\u524d\u72b6\u6001");
  Add("Activo", "Active", "Ativo", "Actif", "\u5df2\u542f\u7528");
  Add("Desactivado", "Disabled", "Desativado", "D\u00e9sactiv\u00e9", "\u5df2\u7981\u7528");
  Add("En el juego", "In the game", "No jogo", "Dans le jeu", "\u5728\u6e38\u620f\u4e2d");
  Add("Reinstalar", "Reinstall", "Reinstalar", "R\u00e9installer", "\u91cd\u65b0\u5b89\u88c5");
  Add("Cancelar", "Cancel", "Cancelar", "Annuler", "\u53d6\u6d88");
  Add("Ya instalado: al instalar te pide confirmaci\u00f3n", "Already installed: installing will ask for confirmation", "J\u00e1 instalado: ao instalar pede confirma\u00e7\u00e3o", "D\u00e9j\u00e0 install\u00e9 : l'installation demandera confirmation", "\u5df2\u5b89\u88c5\uff1a\u5b89\u88c5\u65f6\u4f1a\u8981\u6c42\u786e\u8ba4");
  Add("No hace falta en reemplazo", "Not needed for replace", "N\u00e3o precisa na substitui\u00e7\u00e3o", "Inutile en remplacement", "\u66ff\u6362\u65f6\u4e0d\u9700\u8981");
   Add("Auto reemplazado", "Replaced car", "Carro substituído", "Voiture remplacée", "被替换的车辆");
   Add("Nombre instalado", "Installed name", "Nome instalado", "Nom installé", "已安装名称");
   Add("Tiempo de instalación", "Install time", "Tempo de instalação", "Temps d'installation", "安装时间");
   Add("Próximo paso", "Next step", "Próximo passo", "Prochaine étape", "下一步");
   Add("Detalle", "Details", "Detalhe", "Détail", "详情");
   Add("Ver mods instalados", "View installed mods", "Ver mods instalados", "Voir les mods installés", "查看已安装模组");
   Add("Listo", "Done", "Pronto", "Terminé", "完成");
   Add("Reiniciá el runner y spawnealo con tu trainer por este nombre.", "Restart the runner and spawn it with your trainer using this name.", "Reinicie o runner e faça spawn com seu trainer usando este nome.", "Redémarrez le runner et faites-le apparaître avec votre trainer sous ce nom.", "重新启动运行器，并用修改器以此名称生成它。");
   Add("Reiniciá el runner. No necesita trainer: aparece en el tráfico viéndose como este mod.", "Restart the runner. No trainer needed: it appears in traffic looking like this mod.", "Reinicie o runner. Não precisa de trainer: aparece no tráfego com a aparência deste mod.", "Redémarrez le runner. Pas besoin de trainer : il apparaît dans la circulation avec l'apparence de ce mod.", "重新启动运行器。无需修改器：它会以此模组的外观出现在交通中。");
   Add("Reiniciá el runner y andá al punto del mapa que confirmaste.", "Restart the runner and go to the map point you confirmed.", "Reinicie o runner e vá ao ponto do mapa que você confirmou.", "Redémarrez le runner et allez au point de la carte que vous avez confirmé.", "重新启动运行器，并前往你确认的地图位置点。");
   Add("Reiniciá el runner y spawneá/elegí el ped con tu trainer por este nombre.", "Restart the runner and spawn/choose the ped with your trainer using this name.", "Reinicie o runner e faça spawn/escolha o ped com seu trainer usando este nome.", "Redémarrez le runner et faites apparaître/choisissez le ped avec votre trainer sous ce nom.", "重新启动运行器，并用修改器以此名称生成/选择该 ped。");
   Add("Reiniciá el runner para ver el paquete en el juego.", "Restart the runner to see the package in game.", "Reinicie o runner para ver o pacote no jogo.", "Redémarrez le runner pour voir le paquet en jeu.", "重新启动运行器，在游戏中查看该包。");
   Add("Versión 1.6.1  ·  para cualquier runner de GTA VI", "Version 1.6.1  ·  for any GTA VI runner", "Versão 1.6.1  ·  para qualquer runner de GTA VI", "Version 1.6.1  ·  pour n'importe quel runner GTA VI", "版本 1.6.1  ·  适用于任何 GTA VI 运行器");
   Add("Instalando… no cierres la ventana", "Installing… do not close the window", "Instalando… não feche a janela", "Installation… ne fermez pas la fenêtre", "正在安装…请勿关闭窗口");
   Add("✅ Instalado y verificado", "✅ Installed and verified", "✅ Instalado e verificado", "✅ Installé et vérifié", "✅ 已安装并验证");
   Add("⚠️ No se instalo", "⚠️ Not installed", "⚠️ Não instalado", "⚠️ Non installé", "⚠️ 未安装");
   Add("Versión 1.6.0  ·  para cualquier runner de GTA VI", "Version 1.6.0  ·  for any GTA VI runner", "Versão 1.6.0  ·  para qualquer runner de GTA VI", "Version 1.6.0  ·  pour n'importe quel runner GTA VI", "版本 1.6.0  ·  适用于任何 GTA VI 运行器");
   Add("Versión 1.5.1  ·  para cualquier runner de GTA VI", "Version 1.5.1  ·  for any GTA VI runner", "Versão 1.5.1  ·  para qualquer runner de GTA VI", "Version 1.5.1  ·  pour n'importe quel runner GTA VI", "版本 1.5.1  ·  适用于任何 GTA VI 运行器");
   Add("Vehículos, ropa, mapas y vinilos de GTA, Assetto Corsa, BeamNG y modelos 3D, con vista previa real desde el archivo. Addon o reemplazo: vos elegís.\r\nUn solo .exe autónomo: no hay que instalar nada más.", "Vehicles, clothing, maps and vinyls from GTA, Assetto Corsa, BeamNG and 3D models, with a real preview from the file. Addon or replace: you choose.\r\nOne single standalone .exe: nothing else to install.", "Veículos, roupas, mapas e vinilos de GTA, Assetto Corsa, BeamNG e modelos 3D, com pré-visualização real a partir do arquivo. Addon ou substituição: você escolhe.\r\nUm único .exe autônomo: não é preciso instalar mais nada.", "Véhicules, vêtements, cartes et vinyles de GTA, Assetto Corsa, BeamNG et modèles 3D, avec un aperçu réel depuis le fichier. Addon ou remplacement : vous choisissez.\r\nUn seul .exe autonome : rien d'autre à installer.", "来自 GTA、Assetto Corsa、BeamNG 和 3D 模型的车辆、服装、地图和贴纸，并根据文件提供真实预览。Addon 或替换：由你选择。\r\n一个独立的 .exe：无需安装其他任何东西。");
   Add("Vehículos, ropa, mapas y vinilos de GTA, Assetto Corsa, BeamNG y modelos 3D, con vista previa real desde el archivo. Addon o reemplazo: vos elegís.\nUn solo .exe autónomo: no hay que instalar nada más.", "Vehicles, clothing, maps and vinyls from GTA, Assetto Corsa, BeamNG and 3D models, with a real preview from the file. Addon or replace: you choose.\nOne single standalone .exe: nothing else to install.", "Veículos, roupas, mapas e vinilos de GTA, Assetto Corsa, BeamNG e modelos 3D, com pré-visualização real a partir do arquivo. Addon ou substituição: você escolhe.\nUm único .exe autônomo: não é preciso instalar mais nada.", "Véhicules, vêtements, cartes et vinyles de GTA, Assetto Corsa, BeamNG et modèles 3D, avec un aperçu réel depuis le fichier. Addon ou remplacement : vous choisissez.\nUn seul .exe autonome : rien d'autre à installer.", "来自 GTA、Assetto Corsa、BeamNG 和 3D 模型的车辆、服装、地图和贴纸，并根据文件提供真实预览。Addon 或替换：由你选择。\n一个独立的 .exe：无需安装其他任何东西。");
   Add("Mods de GTA, Assetto Corsa, BeamNG y modelos 3D, con vista previa real desde el archivo. Addon o reemplazo: vos elegís.\r\nUn solo .exe autónomo: no hay que instalar nada más.", "GTA, Assetto Corsa, BeamNG mods and 3D models, with a real preview from the file. Addon or replace: you choose.\r\nOne single standalone .exe: nothing else to install.", "Mods de GTA, Assetto Corsa, BeamNG e modelos 3D, com pré-visualização real a partir do arquivo. Addon ou substituição: você escolhe.\r\nUm único .exe autônomo: não é preciso instalar mais nada.", "Mods GTA, Assetto Corsa, BeamNG et modèles 3D, avec un aperçu réel depuis le fichier. Addon ou remplacement : vous choisissez.\r\nUn seul .exe autonome : rien d'autre à installer.", "GTA、Assetto Corsa、BeamNG 模组和 3D 模型，并根据文件提供真实预览。Addon 或替换：由你选择。\r\n一个独立的 .exe：无需安装其他任何东西。");
   Add("Lector GTA V: CodeWalker.Core (dexyfex)  ·  SharpCompress y SharpDX (MIT)", "GTA V reader: CodeWalker.Core (dexyfex)  ·  SharpCompress and SharpDX (MIT)", "Leitor GTA V: CodeWalker.Core (dexyfex)  ·  SharpCompress e SharpDX (MIT)", "Lecteur GTA V : CodeWalker.Core (dexyfex)  ·  SharpCompress et SharpDX (MIT)", "GTA V 读取器：CodeWalker.Core (dexyfex)  ·  SharpCompress 和 SharpDX (MIT)");
   Add("Listo para convertir", "Ready to convert", "Pronto para converter", "Prêt à convertir", "准备好转换");
   Add("Dejemos todo listo", "Let's get everything ready", "Vamos deixar tudo pronto", "Laissons tout prêt", "让我们把一切准备好");
   Add("Tres chequeos y a jugar. Nada se instala sin tu permiso y tus archivos originales no se toca.", "Three checks and off you play. Nothing is installed without your permission and tus archivos originales is not touched.", "Três verificações e a jogar. Nada se instala sem sua permissão e tus archivos originales não se toca.", "Trois vérifications et à vous de jouer. Rien ne s'installe sans votre permission et tus archivos originales n'est pas touché.", "三项检查，然后就可以玩了。未经你许可不会安装任何东西，也不会触碰 tus archivos originales。");
   Add("Addon: se spawnea con trainer (Menyoo/Kerosene) por nombre/hash, no va al tráfico.\r\nReemplazo: no necesita trainer, aparece en el tráfico.", "Addon: spawn it with a trainer (Menyoo/Kerosene) by name/hash, it does not go into traffic.\r\nReplace: needs no trainer, appears in traffic.", "Addon: spawn com trainer (Menyoo/Kerosene) por nome/hash, não vai ao tráfego.\r\nSubstituição: não precisa de trainer, aparece no tráfego.", "Addon : spawn avec un trainer (Menyoo/Kerosene) par nom/hash, il ne va pas dans la circulation.\r\nRemplacement : pas besoin de trainer, apparaît dans la circulation.", "Addon：用修改器（Menyoo/Kerosene）按名称/哈希生成，不进入交通。\r\n替换：无需修改器，出现在交通中。");
   Add("Elegir runner…", "Choose runner…", "Escolher runner…", "Choisir le runner…", "选择运行器…");
   Add("Instalar loader loose", "Install loose loader", "Instalar loader loose", "Installer le loader loose", "安装 loose 加载器");
   Add("Empezar", "Start", "Começar", "Commencer", "开始");
   Add("Primero elegí la carpeta del runner.", "First choose the runner folder.", "Primeiro escolha a pasta do runner.", "Choisissez d'abord le dossier du runner.", "请先选择运行器文件夹。");
   Add("Primero elegí la carpeta del runner con «Cambiar ruta».", "First choose the runner folder with “Change path”.", "Primeiro escolha a pasta do runner com «Alterar caminho».", "Choisissez d'abord le dossier du runner avec « Changer le chemin ».", "请先通过“更改路径”选择运行器文件夹。");
   Add("Primero elegí la carpeta del runner con «Cambiar ruta». No se instaló nada.", "First choose the runner folder with “Change path”. Nothing was installed.", "Primeiro escolha a pasta do runner com «Alterar caminho». Nada foi instalado.", "Choisissez d'abord le dossier du runner avec « Changer le chemin ». Rien n'a été installé.", "请先通过“更改路径”选择运行器文件夹。没有安装任何东西。");
   Add("Elegí la carpeta del runner (Clancy, Victory, Vodka o el que uses; la que contiene mods)", "Choose the runner folder (Clancy, VIctory, Vodka, LMB or whichever you use; the one containing mods)", "Escolha a pasta do runner (Clancy, Victory, Vodka ou o que você usar; a que contém mods)", "Choisissez le dossier du runner (Clancy, Victory, Vodka ou celui que vous utilisez ; celui qui contient mods)", "选择运行器文件夹（Clancy、Victory、Vodka 或你使用的；包含 mods 的那个）");
   Add("Elegí primero la carpeta del runner.", "Choose the runner folder first.", "Escolha primeiro a pasta do runner.", "Choisissez d'abord le dossier du runner.", "请先选择运行器文件夹。");
   Add("Elegí la carpeta del runner", "Choose the runner folder", "Escolha a pasta do runner", "Choisissez le dossier du runner", "选择运行器文件夹");
   Add("Es la carpeta principal de Clancy, VIctory, Vodka, LMB o el runner que uses: la que contiene la carpeta mods. No elijas mods ni la carpeta del juego GTA VI.", "It is the main folder of Clancy, Victory, Vodka or whichever runner you use: the one containing the mods folder. Do not choose mods or the GTA VI game folder.", "É a pasta principal do Clancy, Victory, Vodka ou do runner que você usar: a que contém a pasta mods. Não escolha mods nem a pasta do jogo GTA VI.", "C'est le dossier principal de Clancy, Victory, Vodka ou du runner que vous utilisez : celui qui contient le dossier mods. Ne choisissez ni mods ni le dossier du jeu GTA VI.", "这是 Clancy、Victory、Vodka 或你使用的运行器的主文件夹：包含 mods 文件夹的那个。不要选择 mods，也不要选择 GTA VI 游戏文件夹。");
   Add("Runners detectados en tu PC", "Runners detected on your PC", "Runners detectados no seu PC", "Runners détectés sur votre PC", "在你的电脑上检测到的运行器");
   Add("No detecté runners en Descargas, Escritorio ni Documentos. Buscalo manualmente abajo.", "I detected no runners in Downloads, Desktop or Documents. Look for it manually below.", "Não detectei runners em Downloads, Área de Trabalho nem Documentos. Procure manualmente abaixo.", "Je n'ai détecté aucun runner dans Téléchargements, Bureau ni Documents. Cherchez-le manuellement ci-dessous.", "在下载、桌面或文档中未检测到运行器。请在下方手动查找。");
   Add("Buscar carpeta…", "Browse folder…", "Procurar pasta…", "Parcourir le dossier…", "浏览文件夹…");
   Add("Usar este runner", "Use this runner", "Usar este runner", "Utiliser ce runner", "使用此运行器");
   Add("Elegí la carpeta principal del runner (la que contiene mods)", "Choose the runner's main folder (the one containing mods)", "Escolha a pasta principal do runner (a que contém mods)", "Choisissez le dossier principal du runner (celui qui contient mods)", "选择运行器的主文件夹（包含 mods 的那个）");
   Add("Esa carpeta no parece un runner: adentro tiene que estar la carpeta mods. Elegí la carpeta principal, no mods ni el juego.", "That folder does not look like a runner: the mods folder must be inside it. Choose the main folder, not mods or the game.", "Essa pasta não parece um runner: dentro tem que estar a pasta mods. Escolha a pasta principal, não mods nem o jogo.", "Ce dossier ne ressemble pas à un runner : le dossier mods doit être dedans. Choisissez le dossier principal, pas mods ni le jeu.", "该文件夹看起来不像运行器：里面必须有 mods 文件夹。请选择主文件夹，不要选 mods 或游戏。");
   Add("Runner válido", "Valid runner", "Runner válido", "Runner valide", "有效的运行器");
   Add("loader loose listo", "loose loader ready", "loader loose pronto", "loader loose prêt", "loose 加载器就绪");
   Add("loader loose falta", "loose loader missing", "loader loose falta", "loader loose manquant", "loose 加载器缺失");
   Add("Carpeta del runner", "Runner folder", "Pasta do runner", "Dossier du runner", "运行器文件夹");
   Add("Ruta manual", "Manual path", "Caminho manual", "Chemin manuel", "手动路径");
   Add("Punto del mapa addon", "Addon map point", "Ponto do mapa addon", "Point de la carte addon", "Addon 地图位置点");
   Add("Confirmá dónde va el lugar nuevo en GTA VI (x,y,z). El punto inicial es solo un punto de partida: si queda flotando o enterrado, reinstalalo con otro punto.", "Confirm where the new place goes in GTA VI (x,y,z). The initial point is only a starting point: if it ends up floating or buried, reinstall it with another point.", "Confirme onde vai o lugar novo no GTA VI (x,y,z). O ponto inicial é só um ponto de partida: se ficar flutuando ou enterrado, reinstale com outro ponto.", "Confirmez où va le nouveau lieu dans GTA VI (x,y,z). Le point initial n'est qu'un point de départ : s'il flotte ou est enterré, réinstallez-le avec un autre point.", "确认新地点在 GTA VI 中的位置（x,y,z）。初始点只是起点：如果它悬空或被埋住，请用另一个点重新安装。");
   Add("Usar este punto", "Use this point", "Usar este ponto", "Utiliser ce point", "使用此位置点");
   Add("Punto inválido: usá el formato x,y,z (ejemplo 0,0,50).", "Invalid point: use the x,y,z format (example 0,0,50).", "Ponto inválido: use o formato x,y,z (exemplo 0,0,50).", "Point invalide : utilisez le format x,y,z (exemple 0,0,50).", "位置点无效：请使用 x,y,z 格式（例如 0,0,50）。");
   Add("Extrayendo el mod…", "Extracting the mod…", "Extraindo o mod…", "Extraction du mod…", "正在解压模组…");
   Add("Detectando el juego y buscando el modelo…", "Detecting the game and looking for the model…", "Detectando o jogo e procurando o modelo…", "Détection du jeu et recherche du modèle…", "正在检测游戏并查找模型…");
   Add("Leyendo el modelo y aplicando texturas…", "Reading the model and applying textures…", "Lendo o modelo e aplicando texturas…", "Lecture du modèle et application des textures…", "正在读取模型并应用纹理…");
   Add("Leyendo el mod…", "Reading the mod…", "Lendo o mod…", "Lecture du mod…", "正在读取模组…");
   Add("Generando la vista previa 3D…", "Generating the 3D preview…", "Gerando a pré-visualização 3D…", "Génération de l'aperçu 3D…", "正在生成 3D 预览…");
   Add("Cancelando la carga anterior…", "Cancelling the previous load…", "Cancelando o carregamento anterior…", "Annulation du chargement précédent…", "正在取消之前的加载…");
   Add("Trabajando…", "Working…", "Trabalhando…", "Travail en cours…", "处理中…");
   Add("Carga cancelada.", "Load cancelled.", "Carregamento cancelado.", "Chargement annulé.", "加载已取消。");
   Add("Carga cancelada. Elegí otro mod cuando quieras.", "Load cancelled. Choose another mod whenever you want.", "Carregamento cancelado. Escolha outro mod quando quiser.", "Chargement annulé. Choisissez un autre mod quand vous voulez.", "加载已取消。随时选择另一个模组。");
   Add("Esperá a que termine la carga (o cancelala) antes de convertir.", "Wait for the load to finish (or cancel it) before converting.", "Espere o carregamento terminar (ou cancele) antes de converter.", "Attendez la fin du chargement (ou annulez-le) avant de convertir.", "请等待加载完成（或取消）后再转换。");
   Add("Primero arrastrá un mod.", "Drag a mod first.", "Primeiro arraste um mod.", "Glissez d'abord un mod.", "请先拖入一个模组。");
   Add("no se pudo leer", "could not be read", "não pôde ser lido", "impossible à lire", "无法读取");
   Add("Este modelo no trae interior", "This model has no interior", "Este modelo não tem interior", "Ce modèle n'a pas d'intérieur", "此模型没有内饰");
   Add("No pude instalar el loader: falta el componente en el programa. No se tocó tus archivos originales.", "I could not install the loader: the component is missing from the program. tus archivos originales was not touched.", "Não pude instalar o loader: falta o componente no programa. tus archivos originales não foi tocado.", "Je n'ai pas pu installer le loader : le composant manque dans le programme. tus archivos originales n'a pas été touché.", "无法安装加载器：程序中缺少该组件。未触碰 tus archivos originales。");
   Add("No se encontraron archivos .zft para instalar.", "No .zft files were found to install.", "Não foram encontrados arquivos .zft para instalar.", "Aucun fichier .zft trouvé à installer.", "未找到要安装的 .zft 文件。");
   Add("El modelo no trae geometría legible.", "The model has no readable geometry.", "O modelo não traz geometria legível.", "Le modèle n'a pas de géométrie lisible.", "模型没有可读的几何体。");
   Add("El conversor no separó ninguna parte del modelo.", "The converter did not separate any part of the model.", "O conversor não separou nenhuma parte do modelo.", "Le convertisseur n'a séparé aucune partie du modèle.", "转换器没有分离模型的任何部分。");
   Add("No encontré la carpeta del juego GTA VI en launcher.ini del runner.", "I did not find the GTA VI game folder in the runner's launcher.ini.", "Não encontrei a pasta do jogo GTA VI no launcher.ini do runner.", "Je n'ai pas trouvé le dossier du jeu GTA VI dans le launcher.ini du runner.", "在运行器的 launcher.ini 中未找到 GTA VI 游戏文件夹。");
   Add("Mod GTA IV detectado, sin geometría legible en el .wft. No se instaló nada.", "GTA IV mod detected, with no readable geometry in the .wft. Nothing was installed.", "Mod GTA IV detectado, sem geometria legível no .wft. Nada foi instalado.", "Mod GTA IV détecté, sans géométrie lisible dans le .wft. Rien n'a été installé.", "检测到 GTA IV 模组，.wft 中没有可读几何体。没有安装任何东西。");
   Add("Archivo .blend detectado. Exportalo a .glb/.obj/.fbx desde Blender y convertí ese archivo acá.", ".blend file detected. Export it to .glb/.obj/.fbx from Blender and convert that file here.", "Arquivo .blend detectado. Exporte-o para .glb/.obj/.fbx no Blender e converta esse arquivo aqui.", "Fichier .blend détecté. Exportez-le en .glb/.obj/.fbx depuis Blender et convertissez ce fichier ici.", "检测到 .blend 文件。请从 Blender 导出为 .glb/.obj/.fbx，然后在这里转换该文件。");
   Add("Formato no reconocido. Informe en la etapa.", "Unrecognized format. Report in the stage folder.", "Formato não reconhecido. Relatório na etapa.", "Format non reconnu. Rapport dans l'étape.", "无法识别的格式。报告在阶段文件夹中。");
   Add("Assetto Corsa .kn5: se lee directo (geometría, materiales y texturas embebidas) y se convierte a GLB. Si el .kn5 viene encriptado por CSP, no se puede leer sin desencriptarlo.", "Assetto Corsa .kn5: read directly (geometry, materials and embedded textures) and converted to GLB. If the .kn5 is CSP-encrypted, it cannot be read without decrypting it.", "Assetto Corsa .kn5: lê-se direto (geometria, materiais e texturas embutidas) e converte-se para GLB. Se o .kn5 vier criptografado por CSP, não se pode ler sem descriptografá-lo.", "Assetto Corsa .kn5 : lu directement (géométrie, matériaux et textures intégrées) et converti en GLB. Si le .kn5 est chiffré par CSP, impossible de le lire sans le déchiffrer.", "Assetto Corsa .kn5：直接读取（几何体、材质和嵌入纹理）并转换为 GLB。如果 .kn5 被 CSP 加密，不解密就无法读取。");
   Add("BeamNG: detectado por .jbeam/estructura, pero sin .dae legible en el archivo. Si el mod trae el .dae del auto, arrastralo y se convierte a GLB.", "BeamNG: detected by .jbeam/structure, but with no readable .dae in the file. If the mod includes the car's .dae, drag it in and it converts to GLB.", "BeamNG: detectado por .jbeam/estrutura, mas sem .dae legível no arquivo. Se o mod trouxer o .dae do carro, arraste-o e converte-se para GLB.", "BeamNG : détecté par .jbeam/structure, mais sans .dae lisible dans le fichier. Si le mod contient le .dae de la voiture, glissez-le et il se convertit en GLB.", "BeamNG：通过 .jbeam/结构检测到，但文件中没有可读的 .dae。如果模组包含车辆的 .dae，把它拖进来即可转换为 GLB。");
   Add("GTA San Andreas .dff: detectado, pero el modelo no trajo geometría legible (puede ser .dff nativo de consola).", "GTA San Andreas .dff: detected, but the model had no readable geometry (it may be a native console .dff).", "GTA San Andreas .dff: detectado, mas o modelo não trouxe geometria legível (pode ser .dff nativo de console).", "GTA San Andreas .dff : détecté, mais le modèle n'avait pas de géométrie lisible (ce peut être un .dff natif de console).", "GTA San Andreas .dff：已检测到，但模型没有可读几何体（可能是主机原生 .dff）。");
   Add("GTA IV .wft: detectado, pero no se pudo extraer geometría legible del recurso.", "GTA IV .wft: detected, but no readable geometry could be extracted from the resource.", "GTA IV .wft: detectado, mas não se pôde extraer geometria legível do recurso.", "GTA IV .wft : détecté, mais aucune géométrie lisible n'a pu être extraite de la ressource.", "GTA IV .wft：已检测到，但无法从资源中提取可读几何体。");
   Add("Instalando addon en el runner: puede tardar minutos y reconstruir varios GB en mods\\rpf (sin tocar tus archivos originales original)…", "Installing addon in the runner: it can take minutes and rebuild several GB in mods\\rpf (without touching the original tus archivos originales)…", "Instalando addon no runner: pode demorar minutos e reconstruir vários GB em mods\\rpf (sem tocar o tus archivos originales original)…", "Installation de l'addon dans le runner : cela peut prendre des minutes et reconstruire plusieurs Go dans mods\\rpf (sans toucher le tus archivos originales original)…", "正在运行器中安装 addon：可能需要几分钟，并在 mods\\rpf 中重建数 GB（不触碰原始 tus archivos originales）…");
   Add("Instalando el ped addon en el runner…", "Installing the ped addon in the runner…", "Instalando o ped addon no runner…", "Installation du ped addon dans le runner…", "正在运行器中安装 ped addon…");
   Add("Generando .zft (hi/mid/far)…", "Generating .zft (hi/mid/far)…", "Gerando .zft (hi/mid/far)…", "Génération .zft (hi/mid/far)…", "正在生成 .zft（hi/mid/far）…");
   Add("Leyendo el modelo…", "Reading the model…", "Lendo o modelo…", "Lecture du modèle…", "正在读取模型…");
   Add("vicerpf no puede releer un mod legado ya instalado; instalo el addon aislado y fusiono solo lo nuevo, sin tocar tus mods instalados ni tus archivos originales…", "vicerpf cannot re-read an already installed legacy mod; I install the addon isolated and merge only the new part, without touching your installed mods or tus archivos originales…", "vicerpf não pode reler um mod legado já instalado; instalo o addon isolado e fusiono só o novo, sem tocar nos seus mods instalados nem tus archivos originales…", "vicerpf ne peut pas relire un mod hérité déjà installé ; j'installe l'addon isolé et je fusionne seulement le nouveau, sans toucher à vos mods installés ni à tus archivos originales…", "vicerpf 无法重新读取已安装的旧模组；我将隔离安装 addon 并仅合并新部分，不触碰你已安装的模组或 tus archivos originales…");
   Add("vicerpf no puede releer un mod legado ya instalado; instalo el paquete aislado y fusiono solo lo nuevo, sin tocar tus mods instalados ni tus archivos originales…", "vicerpf cannot re-read an already installed legacy mod; I install the package isolated and merge only the new part, without touching your installed mods or tus archivos originales…", "vicerpf não pode reler um mod legado já instalado; instalo o pacote isolado e fusiono só o novo, sem tocar nos seus mods instalados nem tus archivos originales…", "vicerpf ne peut pas relire un mod hérité déjà installé ; j'installe le paquet isolé et je fusionne seulement le nouveau, sans toucher à vos mods installés ni à tus archivos originales…", "vicerpf 无法重新读取已安装的旧模组；我将隔离安装包并仅合并新部分，不触碰你已安装的模组或 tus archivos originales…");
   Add("vicerpf no puede releer un mod legado; instalo el ped aislado y fusiono solo lo nuevo…", "vicerpf cannot re-read a legacy mod; I install the ped isolated and merge only the new part…", "vicerpf não pode reler um mod legado; instalo o ped isolado e fusiono só o novo…", "vicerpf ne peut pas relire un mod hérité ; j'installe le ped isolé et je fusionne seulement le nouveau…", "vicerpf 无法重新读取旧模组；我将隔离安装 ped 并仅合并新部分…");
   Add("Registro del addon", "Addon registration", "Registro do addon", "Enregistrement de l'addon", "Addon 注册");
   Add("Instalación del addon", "Addon install", "Instalação do addon", "Installation de l'addon", "Addon 安装");
   Add("Conversión GTA V", "GTA V conversion", "Conversão GTA V", "Conversion GTA V", "GTA V 转换");
   Add("Búsqueda del donante", "Donor search", "Busca do doador", "Recherche du donneur", "供体查找");
   Add("Conversión del donante", "Donor conversion", "Conversão do doador", "Conversion du donneur", "供体转换");
   Add("Separación del modelo", "Model split", "Separação do modelo", "Séparation du modèle", "模型分离");
   Add("Generación .zft", ".zft generation", "Geração .zft", "Génération .zft", ".zft 生成");
   Add("Manifiesto del paquete", "Package manifest", "Manifesto do pacote", "Manifeste du paquet", "包清单");
   Add("Instalación del paquete", "Package install", "Instalação do pacote", "Installation du paquet", "包安装");
   Add("Conversión de ropa/ped GTA V", "GTA V clothing/ped conversion", "Conversão de roupa/ped GTA V", "Conversion vêtements/ped GTA V", "GTA V 服装/ped 转换");
   Add("Instalación del ped addon", "Ped addon install", "Instalação do ped addon", "Installation du ped addon", "Ped addon 安装");
   Add("Conversión del mapa GTA V", "GTA V map conversion", "Conversão do mapa GTA V", "Conversion de la carte GTA V", "GTA V 地图转换");
   Add("Instalación del mapa addon", "Map addon install", "Instalação do mapa addon", "Installation de la carte addon", "地图 addon 安装");
   Add("Fusion aislada OK", "Isolated merge OK", "Fusão isolada OK", "Fusion isolée OK", "隔离合并成功");
   Add("Fallback aislado por geometria legada no legible para vicerpf 0.11.", "Isolated fallback due to legacy geometry unreadable by vicerpf 0.11.", "Fallback isolado por geometria legada não legível para vicerpf 0.11.", "Repli isolé à cause d'une géométrie héritée illisible pour vicerpf 0.11.", "由于旧几何体对 vicerpf 0.11 不可读而隔离回退。");
   Add("Ped addon con nombre propio · spawn con trainer", "Ped addon with its own name · spawn with a trainer", "Ped addon com nome próprio · spawn com trainer", "Ped addon avec son propre nom · spawn avec un trainer", "带独立名称的 ped addon · 用修改器生成");
   Add("Lugar addon · confirmás el punto antes de convertir", "Addon place · you confirm the point before converting", "Lugar addon · você confirma o ponto antes de converter", "Lieu addon · vous confirmez le point avant de convertir", "Addon 地点 · 转换前确认位置点");
   Add("Paquete GTA VI · sin tocar tus archivos originales original", "GTA VI package · original tus archivos originales untouched", "Pacote GTA VI · sem tocar o tus archivos originales original", "Paquet GTA VI · tus archivos originales original intact", "GTA VI 包 · 不触碰原始 tus archivos originales");
   Add("Compactos · GTA VI", "Compacts · GTA VI", "Compactos · GTA VI", "Compactes · GTA VI", "紧凑型 · GTA VI");
   Add("Sedanes · GTA VI", "Sedans · GTA VI", "Sedãs · GTA VI", "Berlines · GTA VI", "轿车 · GTA VI");
   Add("SUV · GTA VI", "SUV · GTA VI", "SUV · GTA VI", "SUV · GTA VI", "SUV · GTA VI");
   Add("Camionetas · GTA VI", "Pickups · GTA VI", "Picapes · GTA VI", "Pick-ups · GTA VI", "皮卡 · GTA VI");
   Add("Todoterreno · GTA VI", "Off-road · GTA VI", "Off-road · GTA VI", "Tout-terrain · GTA VI", "越野 · GTA VI");
   Add("Deportivos · GTA VI", "Sports cars · GTA VI", "Esportivos · GTA VI", "Sportives · GTA VI", "跑车 · GTA VI");
   Add("Superdeportivos · GTA VI", "Supercars · GTA VI", "Superesportivos · GTA VI", "Supercars · GTA VI", "超级跑车 · GTA VI");
   Add("Clásicos · GTA VI", "Classics · GTA VI", "Clássicos · GTA VI", "Classiques · GTA VI", "经典车 · GTA VI");
   Add("Motos · GTA VI", "Motorcycles · GTA VI", "Motos · GTA VI", "Motos · GTA VI", "摩托车 · GTA VI");
   Add("Vans · GTA VI", "Vans · GTA VI", "Vans · GTA VI", "Vans · GTA VI", "厢式车 · GTA VI");
   Add("Camiones · GTA VI", "Trucks · GTA VI", "Caminhões · GTA VI", "Camions · GTA VI", "卡车 · GTA VI");
   Add("Buses · GTA VI", "Buses · GTA VI", "Ônibus · GTA VI", "Bus · GTA VI", "巴士 · GTA VI");
   Add("Especiales · GTA VI", "Special · GTA VI", "Especiais · GTA VI", "Spéciales · GTA VI", "特殊车辆 · GTA VI");
   Add("Sticker addon en el slot elegido · sin tocar tus archivos originales", "Sticker addon in the chosen slot · tus archivos originales untouched", "Adesivo addon no slot escolhido · sem tocar o tus archivos originales", "Autocollant addon dans l'emplacement choisi · tus archivos originales intact", "所选槽位的贴纸 addon · 不触碰 tus archivos originales");
   Add("Addon o reemplazo", "Addon or replace", "Addon ou substituição", "Addon ou remplacement", "Addon 或替换");
   Add("Ped addon", "Ped addon", "Ped addon", "Ped addon", "Ped addon");
   Add("Lugar addon", "Addon place", "Lugar addon", "Lieu addon", "Addon 地点");
   Add("PNG suelto", "Loose PNG", "PNG solto", "PNG libre", "单独 PNG");
   Add("Con manifiesto", "With manifest", "Com manifesto", "Avec manifeste", "带清单");
   // 1.6.4: selector de tipo en Inicio + vinilo autonomo + Menyoo
   Add("¿Qué querés meter?", "What do you want to add?", "O que você quer colocar?", "Que voulez-vous ajouter ?", "你想添加什么？");
   Add("Elegí el tipo o arrastrá el archivo: se detecta solo y abre su interfaz.", "Pick the type or drag the file: it is detected automatically and opens its interface.", "Escolha o tipo ou arraste o arquivo: ele é detectado sozinho e abre sua interface.", "Choisissez le type ou glissez le fichier : il est détecté automatiquement et ouvre son interface.", "选择类型或拖放文件：会自动识别并打开对应界面。");
   Add("Vehículo", "Vehicle", "Veículo", "Véhicule", "车辆");
   Add("Ropa", "Clothing", "Roupa", "Vêtements", "服装");
   Add("Mapa", "Map", "Mapa", "Carte", "地图");
   Add("Addon o reemplazo\ndonante y trainer", "Addon or replace\ndonor and trainer", "Addon ou substituição\ndoador e trainer", "Addon ou remplacement\ndonneur et trainer", "Addon 或替换\n供体与修改器");
   Add("Ped addon\ncon nombre propio", "Ped addon\nwith its own name", "Ped addon\ncom nome próprio", "Ped addon\navec son propre nom", "Ped addon\n带独立名称");
   Add("Lugar addon\nconfirmás el punto", "Addon place\nyou confirm the point", "Lugar addon\nvocê confirma o ponto", "Lieu addon\nvous confirmez le point", "Addon 地点\n确认位置点");
   Add("PNG suelto\nslot, posición y tamaño", "Loose PNG\nslot, position and size", "PNG solto\nslot, posição e tamanho", "PNG libre\nemplacement, position et taille", "单独 PNG\n槽位、位置和大小");
   Add("Paquete GTA VI\ncon manifiesto", "GTA VI package\nwith manifest", "Pacote GTA VI\ncom manifesto", "Paquet GTA VI\navec manifeste", "GTA VI 包\n带清单");
   Add("Vehículo: arrastrá el auto; elegís addon o reemplazo, donante y nombre en el trainer.", "Vehicle: drag the car; choose addon or replace, donor and trainer name.", "Veículo: arraste o carro; escolha addon ou substituição, doador e nome no trainer.", "Véhicule : glissez la voiture ; choisissez addon ou remplacement, donneur et nom dans le trainer.", "车辆：拖放车辆；选择 addon 或替换、供体和修改器名称。");
   Add("Ropa: arrastrá el ped (ydd/zip) y queda como ped addon con su nombre.", "Clothing: drag the ped (ydd/zip) and it becomes a ped addon with its name.", "Roupa: arraste o ped (ydd/zip) e ele vira um ped addon com seu nome.", "Vêtements : glissez le ped (ydd/zip) et il devient un ped addon avec son nom.", "服装：拖放 ped（ydd/zip），它会成为带名称的 ped addon。");
   Add("Mapa: arrastrá el lugar (ymap/zip) y confirmás el punto en el mapa.", "Map: drag the place (ymap/zip) and confirm the point on the map.", "Mapa: arraste o lugar (ymap/zip) e confirme o ponto no mapa.", "Carte : glissez le lieu (ymap/zip) et confirmez le point sur la carte.", "地图：拖放地点（ymap/zip）并在地图上确认位置点。");
   Add("Vinilo: arrastrá un PNG suelto; elegís slot, posición y tamaño, y se genera e instala solo.", "Vinyl: drag a loose PNG; choose slot, position and size, and it is generated and installed automatically.", "Vinil: arraste um PNG solto; escolha slot, posição e tamanho, e ele é gerado e instalado sozinho.", "Vinyle : glissez un PNG libre ; choisissez emplacement, position et taille, il est généré et installé automatiquement.", "贴纸：拖放单独的 PNG；选择槽位、位置和大小，它会自动生成并安装。");
   Add("Paquete: arrastrá el paquete GTA VI (zip o carpeta con vicerpf-mod.json).", "Package: drag the GTA VI package (zip or folder with vicerpf-mod.json).", "Pacote: arraste o pacote GTA VI (zip ou pasta com vicerpf-mod.json).", "Paquet : glissez le paquet GTA VI (zip ou dossier avec vicerpf-mod.json).", "包：拖放 GTA VI 包（zip 或带 vicerpf-mod.json 的文件夹）。");
   Add("Posición en el lienzo", "Position on the canvas", "Posição na tela", "Position sur le canevas", "画布上的位置");
   Add("Tamaño", "Size", "Tamanho", "Taille", "大小");
   Add("Centro", "Center", "Centro", "Centre", "居中");
   Add("Abajo", "Bottom", "Embaixo", "En bas", "底部");
   Add("Arriba", "Top", "Em cima", "En haut", "顶部");
   Add("Izquierda", "Left", "Esquerda", "Gauche", "左侧");
   Add("Derecha", "Right", "Direita", "Droite", "右侧");
   Add("Esquina inferior", "Bottom corner", "Canto inferior", "Coin inférieur", "下角");
   Add("Slot del vinilo (tocá para elegir)", "Vinyl slot (click to choose)", "Slot do vinil (clique para escolher)", "Emplacement du vinyle (cliquez pour choisir)", "贴纸槽位（点击选择）");
   Add("Slot del vinilo", "Vinyl slot", "Slot do vinil", "Emplacement du vinyle", "贴纸槽位");
   Add("¿Dónde va el vinilo?", "Where does the vinyl go?", "Onde vai o vinil?", "Où va le vinyle ?", "贴纸放在哪里？");
   Add("Slots reales de stickers del juego. El vinilo va sobre cualquier auto que tenga ese slot.", "Real sticker slots from the game. The vinyl fits any car that has that slot.", "Slots reais de adesivos do jogo. O vinil vai em qualquer carro que tenha esse slot.", "Emplacements d'autocollants réels du jeu. Le vinyle va sur toute voiture ayant cet emplacement.", "游戏中的真实贴纸槽位。贴纸适用于任何有该槽位的车辆。");
   Add("Luneta trasera", "Rear windscreen", "Vidro traseiro", "Lunette arrière", "后挡风玻璃");
   Add("Parabrisas delantero", "Front windscreen", "Para-brisa dianteiro", "Pare-brise avant", "前挡风玻璃");
   Add("Ventanillas laterales", "Side windows", "Janelas laterais", "Vitres latérales", "侧窗");
   Add("Sunstrip (franja superior)", "Sunstrip (top band)", "Sunstrip (faixa superior)", "Sunstrip (bande supérieure)", "Sunstrip（顶部条带）");
   Add("Lienzo", "Canvas", "Tela", "Canevas", "画布");
   Add("slot genérico, cualquier auto", "generic slot, any car", "slot genérico, qualquer carro", "emplacement générique, toute voiture", "通用槽位，任意车辆");
   Add("Slots reales: luneta, parabrisas, laterales y sunstrip. Sin carrocería ni capó.", "Real slots: rear windscreen, front windscreen, side windows and sunstrip. No bodywork or hood.", "Slots reais: vidro traseiro, para-brisa, laterais e sunstrip. Sem carroceria nem capô.", "Emplacements réels : lunette, pare-brise, vitres latérales et sunstrip. Ni carrosserie ni capot.", "真实槽位：后挡、前挡、侧窗和 sunstrip。没有车身或引擎盖。");
   Add("Nombre del vinilo (editable)", "Vinyl name (editable)", "Nome do vinil (editável)", "Nom du vinyle (modifiable)", "贴纸名称（可编辑）");
   Add("Se instala como sticker addon en el slot elegido.", "It installs as a sticker addon in the chosen slot.", "É instalado como adesivo addon no slot escolhido.", "Il s'installe comme autocollant addon dans l'emplacement choisi.", "它会作为贴纸 addon 安装到所选槽位。");
   Add("Punto del mapa (tocá para cambiar)", "Map point (click to change)", "Ponto do mapa (clique para mudar)", "Point de la carte (cliquez pour changer)", "地图位置点（点击更改）");
   Add("Se confirma al instalar si no lo tocás", "Confirmed at install if you don't touch it", "É confirmado ao instalar se você não mexer", "Confirmé à l'installation si vous n'y touchez pas", "如果不更改，安装时会确认");
   Add("Ped destino", "Target ped", "Ped destino", "Ped cible", "目标 ped");
   Add("Ped addon nuevo", "New ped addon", "Novo ped addon", "Nouveau ped addon", "新的 ped addon");
   Add("Manifiesto vicerpf-mod.json", "vicerpf-mod.json manifest", "Manifesto vicerpf-mod.json", "Manifeste vicerpf-mod.json", "vicerpf-mod.json 清单");
   Add("Vinilo suelto (imagen)", "Loose vinyl (image)", "Vinil solto (imagem)", "Vinyle libre (image)", "单独贴纸（图片）");
   Add("Versión 1.6.5  ·  para cualquier runner de GTA VI", "Version 1.6.5  ·  for any GTA VI runner", "Versão 1.6.5  ·  para qualquer runner de GTA VI", "Version 1.6.5  ·  pour n'importe quel runner GTA VI", "版本 1.6.5  ·  适用于任何 GTA VI 运行器");
   Add("Versión 1.6.4  ·  para cualquier runner de GTA VI", "Version 1.6.4  ·  for any GTA VI runner", "Versão 1.6.4  ·  para qualquer runner de GTA VI", "Version 1.6.4  ·  pour n'importe quel runner GTA VI", "版本 1.6.4  ·  适用于任何 GTA VI 运行器");
   Add("En Inicio elegí qué querés meter — Vehículo, Ropa, Mapa, Vinilo o Paquete — o soltá el archivo directo: el tipo, el juego y la categoría se detectan solos y salta a su interfaz. San Andreas, IV, V, VI, Assetto Corsa, BeamNG o modelos 3D.", "On Home pick what you want to add — Vehicle, Clothing, Map, Vinyl or Package — or drop the file directly: type, game and category are detected automatically and it jumps to its interface. San Andreas, IV, V, VI, Assetto Corsa, BeamNG or 3D models.", "Em Início escolha o que quer colocar — Veículo, Roupa, Mapa, Vinil ou Pacote — ou solte o arquivo direto: o tipo, o jogo e a categoria são detectados sozinhos e ele salta para sua interface. San Andreas, IV, V, VI, Assetto Corsa, BeamNG ou modelos 3D.", "Sur Accueil choisissez ce que vous voulez ajouter — Véhicule, Vêtements, Carte, Vinyle ou Paquet — ou déposez le fichier directement : le type, le jeu et la catégorie sont détectés automatiquement et il passe à son interface. San Andreas, IV, V, VI, Assetto Corsa, BeamNG ou modèles 3D.", "在主页选择要添加的内容——车辆、服装、地图、贴纸或包——或直接拖放文件：类型、游戏和类别会自动识别并跳转到对应界面。San Andreas、IV、V、VI、Assetto Corsa、BeamNG 或 3D 模型。");
   Add("Vehículo addon: auto nuevo, sin tráfico, spawn con trainer por nombre/hash (queda registrado en Menyoo). Reemplazo: sin trainer, aparece en el tráfico. Ropa: ped addon. Mapa: lugar addon en el punto que confirmás. Vinilo PNG suelto: elegís slot real (luneta, parabrisas, laterales o sunstrip), posición y tamaño, y el paquete se genera e instala solo. Paquete GTA VI: se instala con su manifiesto.", "Vehicle addon: new car, no traffic, spawn with a trainer by name/hash (registered in Menyoo). Replace: no trainer, appears in traffic. Clothing: ped addon. Map: addon place at the point you confirm. Loose PNG vinyl: choose a real slot (rear windscreen, front windscreen, side windows or sunstrip), position and size, and the package is generated and installed automatically. GTA VI package: installs with its manifest.", "Veículo addon: carro novo, sem tráfego, spawn com trainer por nome/hash (fica registrado no Menyoo). Substituição: sem trainer, aparece no tráfego. Roupa: ped addon. Mapa: lugar addon no ponto que você confirma. Vinil PNG solto: escolha um slot real (vidro traseiro, para-brisa, laterais ou sunstrip), posição e tamanho, e o pacote é gerado e instalado sozinho. Pacote GTA VI: instala com seu manifesto.", "Véhicule addon : nouvelle voiture, sans circulation, spawn avec un trainer par nom/hash (enregistré dans Menyoo). Remplacement : sans trainer, apparaît dans la circulation. Vêtements : ped addon. Carte : lieu addon au point que vous confirmez. Vinyle PNG libre : choisissez un emplacement réel (lunette, pare-brise, vitres latérales ou sunstrip), position et taille, et le paquet est généré et installé automatiquement. Paquet GTA VI : s'installe avec son manifeste.", "车辆 addon：新车，不出现在交通中，用修改器按名称/哈希生成（会注册到 Menyoo）。替换：无需修改器，出现在交通中。服装：ped addon。地图：在你确认的位置点生成 addon 地点。单独 PNG 贴纸：选择真实槽位（后挡、前挡、侧窗或 sunstrip）、位置和大小，包会自动生成并安装。GTA VI 包：按其清单安装。");
   Add("Convierte e instala solo, sin Vice City Studio manual. Honesto: una textura de ropa suelta sin estructura de ped no alcanza; el vinilo solo va en slots de vidrio (luneta, parabrisas, laterales, sunstrip), no en carrocería ni capó; un mapa GTA V necesita confirmar el punto; Assetto .kn5 encriptado por CSP no se lee; algunos GTA V muy pesados superan el límite de geometría. Si algo falla, el informe dice qué pasó.", "It converts and installs by itself, no manual Vice City Studio. Honest limits: a loose clothing texture without ped structure is not enough; vinyl only goes on glass slots (rear windscreen, front windscreen, side windows, sunstrip), not bodywork or hood; a GTA V map needs the point confirmed; CSP-encrypted Assetto .kn5 cannot be read; some very heavy GTA V cars exceed the geometry limit. If something fails, the report says what happened.", "Converte e instala sozinho, sem Vice City Studio manual. Limites honestos: uma textura de roupa solta sem estrutura de ped não basta; o vinil só vai em slots de vidro (vidro traseiro, para-brisa, laterais, sunstrip), não em carroceria nem capô; um mapa GTA V precisa confirmar o ponto; .kn5 do Assetto criptografado por CSP não se lê; alguns GTA V muito pesados superam o limite de geometria. Se algo falhar, o relatório diz o que aconteceu.", "Il convertit et installe tout seul, sans Vice City Studio manuel. Limites honnêtes : une texture de vêtement libre sans structure de ped ne suffit pas ; le vinyle ne va que sur les emplacements vitrés (lunette, pare-brise, vitres latérales, sunstrip), pas sur la carrosserie ni le capot ; une carte GTA V nécessite de confirmer le point ; le .kn5 Assetto chiffré par CSP est illisible ; certaines voitures GTA V très lourdes dépassent la limite de géométrie. Si quelque chose échoue, le rapport dit ce qui s'est passé.", "它会自动转换并安装，无需手动使用 Vice City Studio。真实限制：没有 ped 结构的单独服装纹理不够；贴纸只能放在玻璃槽位（后挡、前挡、侧窗、sunstrip），不能放在车身或引擎盖；GTA V 地图需要确认位置点；CSP 加密的 Assetto .kn5 无法读取；一些很重的 GTA V 车辆超过几何限制。如果失败，报告会说明发生了什么。");
  }

  static void Add(string es, string en, string pt, string fr, string zh)
  {
   dictEn[es] = en; dictPt[es] = pt; dictFr[es] = fr; dictZh[es] = zh;
  }

  static Dictionary<string,string> DictFor(string lg)
  {
   Ensure();
   if (lg == "en") return dictEn;
   if (lg == "pt") return dictPt;
   if (lg == "fr") return dictFr;
   if (lg == "zh") return dictZh;
   return null;
  }

  static string L4(string lg, string en, string pt, string fr, string zh)
  {
   if (lg == "pt") return pt;
   if (lg == "fr") return fr;
   if (lg == "zh") return zh;
   return en;
  }

  public static string T(string es)
  {
   return TIn(es, lang);
  }

  static string TIn(string es, string lg)
  {
   if (es == null || es.Length == 0 || lg == "es") return es;
   Dictionary<string,string> d = DictFor(lg);
   string hit;
   if (d != null && d.TryGetValue(es, out hit)) return hit;
   string dyn = Dynamic(es, lg);
   if (dyn != null) return dyn;
   string frag = Fragments(es, lg);
   if (frag != es) return frag;
   return es;
  }

  static bool Pre(string s, string p, out string rest)
  {
   rest = null;
   if (s.StartsWith(p)) { rest = s.Substring(p.Length); return true; }
   return false;
  }

  static Match Rx(string s, string pattern)
  {
   return Regex.Match(s, pattern, RegexOptions.Singleline);
  }

  // Textos dinamicos: nombres, numeros y rutas se conservan tal cual.
  static string Dynamic(string s, string lg)
  {
   Match m;
   string rest;

   // Contadores
   m = Rx(s, @"^(\d+) mods?$");
   if (m.Success) return m.Groups[1].Value + L4(lg, " mods", " mods", " mods", " 个模组");
   m = Rx(s, @"^(\d+) vehículos · (\d+) con foto Menyoo$");
   if (m.Success)
    return m.Groups[1].Value + " " + TIn("vehículos", lg) + " · " +
     m.Groups[2].Value + " " + TIn("con foto Menyoo", lg);
   m = Rx(s, @"^(\d+) activos?  ·  (\d+) desactivados?(?:  ·  (\d+) en el juego sin interruptor)?  ·  (.+)$");
   if (m.Success)
   {
    string r = m.Groups[1].Value + L4(lg, " active", " ativos", " actifs", " 已启用") +
     "  ·  " + m.Groups[2].Value + L4(lg, " disabled", " desativados", " désactivés", " 已禁用");
    if (m.Groups[3].Success)
     r += "  ·  " + m.Groups[3].Value +
      L4(lg, " in the game with no switch", " no jogo sem interruptor",
       " dans le jeu sans interrupteur", " 在游戏中无开关");
    return r + "  ·  " + m.Groups[4].Value;
   }

   // Modo de instalacion anunciado en el estado
   m = Rx(s, @"^Modo (?:reemplazo de (.+?)|addon \(auto nuevo\))\. Tocá (.+)\.$");
   if (m.Success)
   {
    string act = TIn(m.Groups[2].Value, lg);
    if (m.Groups[1].Success)
     return L4(lg,
      "Mode: replace " + m.Groups[1].Value + ". Click " + act + ".",
      "Modo: substituir " + m.Groups[1].Value + ". Clique em " + act + ".",
      "Mode : remplacement de " + m.Groups[1].Value + ". Cliquez sur " + act + ".",
      "模式：替换 " + m.Groups[1].Value + "。点击" + act + "。");
    return L4(lg,
     "Mode: addon (new car). Click " + act + ".",
     "Modo: addon (carro novo). Clique em " + act + ".",
     "Mode : addon (nouvelle voiture). Cliquez sur " + act + ".",
     "模式：addon（新车辆）。点击" + act + "。");
   }
   if (Pre(s, "Modo reemplazo de ", out rest))
    return L4(lg, "Replace mode: ", "Modo substituição: ",
     "Mode remplacement : ", "替换模式：") + rest;
   if (s == "Modo addon (auto nuevo)")
    return L4(lg, "Addon mode (new car)", "Modo addon (carro novo)",
     "Mode addon (nouvelle voiture)", "Addon 模式（新车辆）");
   if (Pre(s, "Tocá ", out rest))
   {
    string core = rest;
    bool dot = core.EndsWith(".");
    if (dot) core = core.Substring(0, core.Length - 1);
    return L4(lg, "Click ", "Clique em ", "Cliquez sur ", "点击") +
     TIn(core, lg) + (dot ? L4(lg, ".", ".", ".", "。") : "");
   }

   // Sidebar / runner / trainer
   m = Rx(s, @"^Runner en uso: (.+?)  ·  (.+)$");
   if (m.Success)
    return L4(lg, "Runner in use: ", "Runner em uso: ",
     "Runner utilisé : ", "正在使用的运行器：") +
     m.Groups[1].Value + "  ·  " + m.Groups[2].Value;
   if (Pre(s, "Trainer: ", out rest)) return "Trainer: " + rest;
   m = Rx(s, @"^Listo: runner (.+?) · (?:trainer (.+?)|sin trainer) · loader loose listo\. Arrastrá tu primer mod\.$");
   if (m.Success)
   {
    string tr = m.Groups[2].Success
     ? L4(lg, "trainer ", "trainer ", "trainer ", "修改器 ") + m.Groups[2].Value
     : L4(lg, "no trainer", "sem trainer", "sans trainer", "无修改器");
    return L4(lg, "Ready: runner ", "Pronto: runner ", "Prêt : runner ", "就绪：运行器 ") +
     m.Groups[1].Value + " · " + tr + " · " +
     L4(lg, "loose loader ready. Drag your first mod.",
      "loader loose pronto. Arraste seu primeiro mod.",
      "loader loose prêt. Glissez votre premier mod.",
      "loose 加载器就绪。拖入你的第一个模组。");
   }
   m = Rx(s, @"^Loader loose listo en (.+?) \(vicerpf_mods\.dll \+ carpeta loose\)\. No se tocó levels\.rpf\.$");
   if (m.Success)
    return L4(lg, "Loose loader ready at ", "Loader loose pronto em ",
     "Loader loose prêt dans ", "Loose 加载器就绪于 ") + m.Groups[1].Value +
     L4(lg, " (vicerpf_mods.dll + loose folder). tus archivos originales was not touched.",
      " (vicerpf_mods.dll + pasta loose). tus archivos originales não foi tocado.",
      " (vicerpf_mods.dll + dossier loose). tus archivos originales n'a pas été touché.",
      "（vicerpf_mods.dll + loose 文件夹）。未触碰 tus archivos originales。");

   // Carga / deteccion
   m = Rx(s, @"^Mod detectado en (\d+) ms(?: \(extracción (?:desde caché|(\d+) ms)\))?\. Revisá el modo y tocá (.+)\.$");
   if (m.Success)
   {
    string ex = "";
    if (s.Contains("desde caché"))
     ex = L4(lg, " (extraction from cache)", " (extração do cache)",
      " (extraction depuis le cache)", "（从缓存解压）");
    else if (m.Groups[2].Success)
     ex = L4(lg, " (extraction ", " (extração ", " (extraction ", "（解压 ") +
      m.Groups[2].Value + " ms)";
    return L4(lg, "Mod detected in ", "Mod detectado em ",
     "Mod détecté en ", "模组检测用时 ") + m.Groups[1].Value + " ms" + ex +
     L4(lg, ". Review the mode and click ", ". Revise o modo e clique em ",
      ". Vérifiez le mode et cliquez sur ", "。检查模式并点击") +
     TIn(m.Groups[3].Value, lg) + L4(lg, ".", ".", ".", "。");
   }
   m = Rx(s, @"^Extrayendo el mod… (\d+) archivos$");
   if (m.Success)
    return TIn("Extrayendo el mod…", lg) + " " + m.Groups[1].Value + " " +
     TIn("archivos", lg);
   string[] stages = new string[] {
    "Leyendo el mod… ", "Extrayendo el mod… ",
    "Detectando el juego y buscando el modelo… ",
    "Leyendo el modelo y aplicando texturas… ",
    "Generando la vista previa 3D… ", "Cancelando la carga anterior… ",
    "Trabajando… " };
   foreach (string st in stages)
    if (Pre(s, st, out rest))
     return TIn(st.TrimEnd(), lg) + " " + rest;

   // Captions de la vista previa
   string[] caps = new string[] {
    "Foto real del mod: ", "Sticker real del vinilo: ",
    "Textura real de la prenda: ", "Foto real de la prenda: ",
    "Foto del mod: ", "Textura real del vinilo: ",
    "Modelo principal del mapa: " };
   string[] capEn = new string[] {
    "Real photo of the mod: ", "Real vinyl sticker: ",
    "Real garment texture: ", "Real garment photo: ",
    "Photo of the mod: ", "Real vinyl texture: ",
    "Main model of the map: " };
   string[] capPt = new string[] {
    "Foto real do mod: ", "Adesivo real do vinil: ",
    "Textura real da peça: ", "Foto real da peça: ",
    "Foto do mod: ", "Textura real do vinil: ",
    "Modelo principal do mapa: " };
   string[] capFr = new string[] {
    "Vraie photo du mod : ", "Vrai autocollant du vinyle : ",
    "Vraie texture du vêtement : ", "Vraie photo du vêtement : ",
    "Photo du mod : ", "Vraie texture du vinyle : ",
    "Modèle principal de la carte : " };
   string[] capZh = new string[] {
    "模组真实照片：", "贴纸真实图案：", "衣物真实纹理：", "衣物真实照片：",
    "模组照片：", "贴纸真实纹理：", "地图主模型：" };
   for (int i = 0; i < caps.Length; i++)
    if (Pre(s, caps[i], out rest))
     return L4(lg, capEn[i], capPt[i], capFr[i], capZh[i]) + rest;
   if (Pre(s, "Modelo principal del mapa (no es el mapa completo) · ", out rest))
    return TIn("Modelo principal del mapa (no es el mapa completo)", lg) +
     " · " + TIn(rest, lg);
   m = Rx(s, @"^(Rotar · rueda zoom · ruedita cámara|Interior · arrastrá para mirar · rueda zoom · doble clic resetea) · (\d+) ms$");
   if (m.Success) return TIn(m.Groups[1].Value, lg) + " · " + m.Groups[2].Value + " ms";
   m = Rx(s, @"^Vista previa 3D del archivo · caché (\d+) ms$");
   if (m.Success)
    return TIn("Vista previa 3D del archivo", lg) + " · " +
     TIn("caché", lg) + " " + m.Groups[1].Value + " ms";
   m = Rx(s, @"^Vista previa 3D del archivo · ([\d.,]+) s$");
   if (m.Success)
    return TIn("Vista previa 3D del archivo", lg) + " · " + m.Groups[1].Value + " s";

   // Donante / modo
   m = Rx(s, @"^El (.+?) del juego se verá como este mod\. Desactivándolo en Mods instalados vuelve el original\.$");
   if (m.Success)
    return L4(lg,
     "The game's " + m.Groups[1].Value + " will look like this mod. Disabling it in Installed mods brings the original back.",
     "O " + m.Groups[1].Value + " do jogo ficará como este mod. Desativando em Mods instalados volta o original.",
     "La " + m.Groups[1].Value + " du jeu ressemblera à ce mod. La désactiver dans Mods installés ramène l'originale.",
     "游戏中的 " + m.Groups[1].Value + " 会变成此模组的外观。在“已安装模组”中禁用它可恢复原车。");
   m = Rx(s, @"^Sin tráfico: spawn con trainer(?: \((.+?)\))? por nombre/hash\.$");
   if (m.Success)
   {
    string who = "";
    if (m.Groups[1].Success)
     who = m.Groups[1].Value == "no detectado"
      ? L4(lg, " (not detected)", " (não detectado)", " (non détecté)", "（未检测到）")
      : " (" + m.Groups[1].Value + ")";
    return L4(lg, "No traffic: spawn with a trainer", "Sem tráfego: spawn com trainer",
     "Pas de circulation : spawn avec un trainer", "不出现在交通中：用修改器生成") +
     who + L4(lg, " by name/hash.", " por nome/hash.", " par nom/hash.", "，按名称/哈希。");
   }
   m = Rx(s, @"^(Vehículos|Ropa|Mapas|Vinilos|Otros)  ·  (.+)$");
   if (m.Success)
    return TIn(m.Groups[1].Value, lg) + "  ·  " + TIn(m.Groups[2].Value, lg);
   m = Rx(s, @"^Reemplaza (.+?)( · loose.*)?$");
   if (m.Success)
    return TIn("Reemplaza", lg) + " " + m.Groups[1].Value +
     (m.Groups[2].Success ? Fragments(m.Groups[2].Value, lg) : "");
   m = Rx(s, @"^([\d.,]+) MB  ·  (\d+) archivos  ·  (.+)$");
   if (m.Success)
    return m.Groups[1].Value + " MB  ·  " + m.Groups[2].Value + " " +
     TIn("archivos", lg) + "  ·  " + m.Groups[3].Value;
   m = Rx(s, @"^(\d+) archivos(?:  ·  (.+?))?(?:  ·  (según su manifiesto|registro vicerpf))?$");
   if (m.Success)
   {
    string r = m.Groups[1].Value + " " + TIn("archivos", lg);
    if (m.Groups[2].Success) r += "  ·  " + m.Groups[2].Value;
    if (m.Groups[3].Success) r += "  ·  " + TIn(m.Groups[3].Value, lg);
    return r;
   }

   m = Rx(s, @"^Instalado (.+)$");
   if (m.Success)
    return L4(lg, "Installed ", "Instalado ", "Installé le ", "安装于 ") + m.Groups[1].Value;
   m = Rx(s, @"^Instalar actualización (.+)$");
   if (m.Success)
    return L4(lg, "Install update ", "Instalar atualização ", "Installer la mise à jour ", "安装更新 ") + m.Groups[1].Value;
   m = Rx(s, @"^Hay una versión nueva: (.+)\. Tocá el botón para descargarla e instalarla\.$");
   if (m.Success)
    return L4(lg, "A new version is available: ", "Há uma versão nova: ", "Une nouvelle version est disponible : ", "有新版本：") + m.Groups[1].Value +
     L4(lg, ". Tap the button to download and install it.", ". Toque no botão para baixar e instalar.", ". Touchez le bouton pour la télécharger et l'installer.", "。点击按钮下载并安装。");
   m = Rx(s, @"^Hay una versión nueva: (.+)\. Tocá el botón otra vez para descargarla e instalarla\.$");
   if (m.Success)
    return L4(lg, "A new version is available: ", "Há uma versão nova: ", "Une nouvelle version est disponible : ", "有新版本：") + m.Groups[1].Value +
     L4(lg, ". Tap the button again to download and install it.", ". Toque no botão de novo para baixar e instalar.", ". Touchez à nouveau le bouton pour la télécharger et l'installer.", "。再次点击按钮下载并安装。");
   m = Rx(s, @"^Ya tenés la última versión \((.+)\)\.$");
   if (m.Success)
    return L4(lg, "You already have the latest version (", "Você já tem a versão mais recente (", "Vous avez déjà la dernière version (", "你已拥有最新版本（") + m.Groups[1].Value + ").";
   m = Rx(s, @"^Buscando actualizaciones en GitHub…$");
   if (m.Success)
    return L4(lg, "Checking GitHub for updates…", "Buscando atualizações no GitHub…", "Recherche de mises à jour sur GitHub…", "正在 GitHub 上检查更新…");
   m = Rx(s, @"^Descargando la actualización (.+)… no cierres la ventana\.$");
   if (m.Success)
    return L4(lg, "Downloading update ", "Baixando a atualização ", "Téléchargement de la mise à jour ", "正在下载更新 ") + m.Groups[1].Value +
     L4(lg, "… do not close the window.", "… não feche a janela.", "… ne fermez pas la fenêtre.", "…请勿关闭窗口。");

   // Biblioteca vacia por categoria
   m = Rx(s, @"^Sin mods de (\S+) instalados(.*)$");
   if (m.Success)
   {
    string cat = TIn(m.Groups[1].Value, lg);
    string tail = m.Groups[2].Value;
    if (tail.StartsWith(" en este runner"))
     return L4(lg,
      "No " + cat + " mods installed in this runner. Drop one on Home and it will appear here.",
      "Nenhum mod de " + cat + " instalado neste runner. Arraste um em Início e ele aparecerá aqui.",
      "Aucun mod " + cat + " installé dans ce runner. Déposez-en un sur Accueil et il apparaîtra ici.",
      "此运行器中没有已安装的" + cat + "模组。把一个拖到主页，它就会出现在这里。");
    if (tail.Contains("Hoy se detectan"))
     return L4(lg,
      "No " + cat + " mods installed. Today they are detected and categorized; installing them is not supported yet.",
      "Nenhum mod de " + cat + " instalado. Hoje são detectados e categorizados; sua instalação ainda não é suportada.",
      "Aucun mod " + cat + " installé. Aujourd'hui ils sont détectés et catégorisés ; leur installation n'est pas encore prise en charge.",
      "没有已安装的" + cat + "模组。目前它们可被检测和分类；尚不支持安装。");
    return L4(lg, "No " + cat + " mods installed", "Nenhum mod de " + cat + " instalado",
     "Aucun mod " + cat + " installé", "没有已安装的" + cat + "模组") +
     Fragments(tail, lg);
   }
   m = Rx(s, @"^Nada para (activar|desactivar) en (\S+)\.$");
   if (m.Success)
    return L4(lg,
     "Nothing to " + (m.Groups[1].Value == "activar" ? "enable" : "disable") +
      " in " + TIn(m.Groups[2].Value, lg) + ".",
     "Nada para " + (m.Groups[1].Value == "activar" ? "ativar" : "desativar") +
      " em " + TIn(m.Groups[2].Value, lg) + ".",
     "Rien à " + (m.Groups[1].Value == "activar" ? "activer" : "désactiver") +
      " dans " + TIn(m.Groups[2].Value, lg) + ".",
     TIn(m.Groups[2].Value, lg) + "中没有可" +
      (m.Groups[1].Value == "activar" ? "启用" : "禁用") + "的模组。");
   m = Rx(s, @"^(Activados|Desactivados) (\d+) mod\(s\) loose de (\S+)\.(.*)$");
   if (m.Success)
   {
    bool on = m.Groups[1].Value == "Activados";
    return L4(lg,
     (on ? "Enabled " : "Disabled ") + m.Groups[2].Value + " loose mod(s) of " +
      TIn(m.Groups[3].Value, lg) + ".",
     (on ? "Ativados " : "Desativados ") + m.Groups[2].Value + " mod(s) loose de " +
      TIn(m.Groups[3].Value, lg) + ".",
     (on ? "Activés " : "Désactivés ") + m.Groups[2].Value + " mod(s) loose de " +
      TIn(m.Groups[3].Value, lg) + ".",
     (on ? "已启用 " : "已禁用 ") + m.Groups[2].Value + " 个" +
      TIn(m.Groups[3].Value, lg) + " loose 模组。") +
     Fragments(m.Groups[4].Value, lg);
   }
   m = Rx(s, @"^¿Borrar definitivamente (.+)\?$");
   if (m.Success)
    return L4(lg, "Delete " + m.Groups[1].Value + " permanently?",
     "Excluir definitivamente " + m.Groups[1].Value + "?",
     "Supprimer définitivement " + m.Groups[1].Value + " ?",
     "永久删除 " + m.Groups[1].Value + "？");
   string[] namePre = new string[] {
    "Borrado: ", "Activado: ", "Desactivado: ", "La carpeta ya no está: " };
   string[] nameEn = new string[] {
    "Deleted: ", "Enabled: ", "Disabled: ", "The folder is gone: " };
   string[] namePt = new string[] {
    "Excluído: ", "Ativado: ", "Desativado: ", "A pasta não está mais: " };
   string[] nameFr = new string[] {
    "Supprimé : ", "Activé : ", "Désactivé : ", "Le dossier n'existe plus : " };
   string[] nameZh = new string[] {
    "已删除：", "已启用：", "已禁用：", "文件夹已不存在：" };
   for (int i = 0; i < namePre.Length; i++)
    if (Pre(s, namePre[i], out rest))
     return L4(lg, nameEn[i], namePt[i], nameFr[i], nameZh[i]) + rest;
   m = Rx(s, @"^vicerpf no puede releer un mod legado ya instalado; instalo (.+?) aislado y fusiono solo lo nuevo, sin tocar tus mods instalados ni levels\.rpf…$");
   if (m.Success)
    return L4(lg,
     "vicerpf cannot re-read an already installed legacy mod; I install " + m.Groups[1].Value + " isolated and merge only the new part, without touching your installed mods or tus archivos originales…",
     "vicerpf não pode reler um mod legado já instalado; instalo " + m.Groups[1].Value + " isolado e fusiono só o novo, sem tocar nos seus mods instalados nem tus archivos originales…",
     "vicerpf ne peut pas relire un mod hérité déjà installé ; j'installe " + m.Groups[1].Value + " isolé et je fusionne seulement le nouveau, sans toucher à vos mods installés ni à tus archivos originales…",
     "vicerpf 无法重新读取已安装的旧模组；我将隔离安装 " + m.Groups[1].Value + " 并仅合并新部分，不触碰你已安装的模组或 tus archivos originales…");
   // Resultados INSTALADO / CONVERTIDO
   m = Rx(s, @"^INSTALADO loose como REEMPLAZO de (.+?) en ([\d.,]+) s \((\d+) archivos, sin tocar levels\.rpf\)\.(.*)$");
   if (m.Success)
    return L4(lg,
     "INSTALLED loose as REPLACE of " + m.Groups[1].Value + " in " + m.Groups[2].Value +
      " s (" + m.Groups[3].Value + " files, without touching tus archivos originales).",
     "INSTALADO loose como SUBSTITUIÇÃO de " + m.Groups[1].Value + " em " + m.Groups[2].Value +
      " s (" + m.Groups[3].Value + " arquivos, sem tocar tus archivos originales).",
     "INSTALLÉ en loose comme REMPLACEMENT de " + m.Groups[1].Value + " en " + m.Groups[2].Value +
      " s (" + m.Groups[3].Value + " fichiers, sans toucher tus archivos originales).",
     "已以 loose 方式安装为替换 " + m.Groups[1].Value + "，用时 " + m.Groups[2].Value +
      " 秒（" + m.Groups[3].Value + " 个文件，不触碰 tus archivos originales）。") +
     Fragments(m.Groups[4].Value, lg);
   m = Rx(s, @"^INSTALADO loose como addon (.+?) \(no reemplaza ningún vehículo\) en ([\d.,]+) s \((\d+) archivos, sin tocar levels\.rpf\)\.(.*)$");
   if (m.Success)
    return L4(lg,
     "INSTALLED loose as addon " + m.Groups[1].Value + " (replaces no vehicle) in " +
      m.Groups[2].Value + " s (" + m.Groups[3].Value + " files, without touching tus archivos originales).",
     "INSTALADO loose como addon " + m.Groups[1].Value + " (não substitui nenhum veículo) em " +
      m.Groups[2].Value + " s (" + m.Groups[3].Value + " arquivos, sem tocar tus archivos originales).",
     "INSTALLÉ en loose comme addon " + m.Groups[1].Value + " (ne remplace aucun véhicule) en " +
      m.Groups[2].Value + " s (" + m.Groups[3].Value + " fichiers, sans toucher tus archivos originales).",
     "已以 loose 方式安装为 addon " + m.Groups[1].Value + "（不替换任何车辆），用时 " +
      m.Groups[2].Value + " 秒（" + m.Groups[3].Value + " 个文件，不触碰 tus archivos originales）。") +
     Fragments(m.Groups[4].Value, lg);
   m = Rx(s, @"^CONVERTIDO E INSTALADO loose como REEMPLAZO de (.+?) en ([\d.,]+) s \((\d+) \.zft, sin tocar levels\.rpf\)\.(.*)$");
   if (m.Success)
    return L4(lg,
     "CONVERTED AND INSTALLED loose as REPLACE of " + m.Groups[1].Value + " in " +
      m.Groups[2].Value + " s (" + m.Groups[3].Value + " .zft, without touching tus archivos originales).",
     "CONVERTIDO E INSTALADO loose como SUBSTITUIÇÃO de " + m.Groups[1].Value + " em " +
      m.Groups[2].Value + " s (" + m.Groups[3].Value + " .zft, sem tocar tus archivos originales).",
     "CONVERTI ET INSTALLÉ en loose comme REMPLACEMENT de " + m.Groups[1].Value + " en " +
      m.Groups[2].Value + " s (" + m.Groups[3].Value + " .zft, sans toucher tus archivos originales).",
     "已转换并以 loose 方式安装为替换 " + m.Groups[1].Value + "，用时 " +
      m.Groups[2].Value + " 秒（" + m.Groups[3].Value + " 个 .zft，不触碰 tus archivos originales）。") +
     Fragments(m.Groups[4].Value, lg);
   m = Rx(s, @"^CONVERTIDO E INSTALADO como addon (.+?) en ([\d.,]+) s \((\d+) \.zft, sin tocar levels\.rpf original\)\.(.*)$");
   if (m.Success)
    return L4(lg,
     "CONVERTED AND INSTALLED as addon " + m.Groups[1].Value + " in " +
      m.Groups[2].Value + " s (" + m.Groups[3].Value + " .zft, without touching the original tus archivos originales).",
     "CONVERTIDO E INSTALADO como addon " + m.Groups[1].Value + " em " +
      m.Groups[2].Value + " s (" + m.Groups[3].Value + " .zft, sem tocar o tus archivos originales original).",
     "CONVERTI ET INSTALLÉ comme addon " + m.Groups[1].Value + " en " +
      m.Groups[2].Value + " s (" + m.Groups[3].Value + " .zft, sans toucher le tus archivos originales original).",
     "已转换并安装为 addon " + m.Groups[1].Value + "，用时 " +
      m.Groups[2].Value + " 秒（" + m.Groups[3].Value + " 个 .zft，不触碰原始 tus archivos originales）。") +
     Fragments(m.Groups[4].Value, lg);
   m = Rx(s, @"^INSTALADO paquete (.+?) de (\S+) en el runner \(sin tocar levels\.rpf original\)\.(.*)$");
   if (m.Success)
    return L4(lg,
     "INSTALLED package " + m.Groups[1].Value + " (" + TIn(m.Groups[2].Value, lg) +
      ") in the runner (without touching the original tus archivos originales).",
     "INSTALADO pacote " + m.Groups[1].Value + " de " + TIn(m.Groups[2].Value, lg) +
      " no runner (sem tocar o tus archivos originales original).",
     "INSTALLÉ paquet " + m.Groups[1].Value + " (" + TIn(m.Groups[2].Value, lg) +
      ") dans le runner (sans toucher le tus archivos originales original).",
     "已在运行器中安装包 " + m.Groups[1].Value + "（" + TIn(m.Groups[2].Value, lg) +
      "，不触碰原始 tus archivos originales）。") + Fragments(m.Groups[3].Value, lg);
   m = Rx(s, @"^INSTALADO ropa/ped como addon (.+?) \(sin tocar levels\.rpf original\)\.(.*)$");
   if (m.Success)
    return L4(lg,
     "INSTALLED clothing/ped as addon " + m.Groups[1].Value +
      " (without touching the original tus archivos originales).",
     "INSTALADO roupa/ped como addon " + m.Groups[1].Value +
      " (sem tocar o tus archivos originales original).",
     "INSTALLÉ vêtements/ped comme addon " + m.Groups[1].Value +
      " (sans toucher le tus archivos originales original).",
     "已安装服装/ped 为 addon " + m.Groups[1].Value + "（不触碰原始 tus archivos originales）。") +
     Fragments(m.Groups[2].Value, lg);
   m = Rx(s, @"^INSTALADO mapa como lugar addon (.+?) en el punto (.+?) \(sin tocar levels\.rpf original\)\.(.*)$");
   if (m.Success)
    return L4(lg,
     "INSTALLED map as addon place " + m.Groups[1].Value + " at point " +
      m.Groups[2].Value + " (without touching the original tus archivos originales).",
     "INSTALADO mapa como lugar addon " + m.Groups[1].Value + " no ponto " +
      m.Groups[2].Value + " (sem tocar o tus archivos originales original).",
     "INSTALLÉ carte comme lieu addon " + m.Groups[1].Value + " au point " +
      m.Groups[2].Value + " (sans toucher le tus archivos originales original).",
     "已安装地图为 addon 地点 " + m.Groups[1].Value + "，位置点 " +
      m.Groups[2].Value + "（不触碰原始 tus archivos originales）。") +
     Fragments(m.Groups[3].Value, lg);
   if (Pre(s, "INSTALADO ", out rest))
    return L4(lg, "INSTALLED ", "INSTALADO ", "INSTALLÉ ", "已安装 ") +
     Fragments(rest, lg);

   // Errores "No se pudo..." y afines
   string[] failPre = new string[] {
    "No se pudo convertir/instalar automáticamente: ",
    "No se pudo instalar el paquete automáticamente: ",
    "No se pudo convertir/instalar la ropa automáticamente: ",
    "No se pudo convertir/instalar el mapa automáticamente: ",
    "No pude instalar el loader loose: " };
   string[] failEn = new string[] {
    "Could not convert/install automatically: ",
    "Could not install the package automatically: ",
    "Could not convert/install the clothing automatically: ",
    "Could not convert/install the map automatically: ",
    "I could not install the loose loader: " };
   string[] failPt = new string[] {
    "Não foi possível converter/instalar automaticamente: ",
    "Não foi possível instalar o pacote automaticamente: ",
    "Não foi possível converter/instalar a roupa automaticamente: ",
    "Não foi possível converter/instalar o mapa automaticamente: ",
    "Não pude instalar o loader loose: " };
   string[] failFr = new string[] {
    "Impossible de convertir/installer automatiquement : ",
    "Impossible d'installer le paquet automatiquement : ",
    "Impossible de convertir/installer les vêtements automatiquement : ",
    "Impossible de convertir/installer la carte automatiquement : ",
    "Je n'ai pas pu installer le loader loose : " };
   string[] failZh = new string[] {
    "无法自动转换/安装：", "无法自动安装包：", "无法自动转换/安装服装：",
    "无法自动转换/安装地图：", "无法安装 loose 加载器：" };
   for (int i = 0; i < failPre.Length; i++)
    if (Pre(s, failPre[i], out rest))
     return L4(lg, failEn[i], failPt[i], failFr[i], failZh[i]) +
      Fragments(rest, lg);
   m = Rx(s, @"^No se pudo instalar ningún \.zft \((\d+) errores\)\.$");
   if (m.Success)
    return L4(lg,
     "No .zft could be installed (" + m.Groups[1].Value + " errors).",
     "Não foi possível instalar nenhum .zft (" + m.Groups[1].Value + " erros).",
     "Aucun .zft n'a pu être installé (" + m.Groups[1].Value + " erreurs).",
     "未能安装任何 .zft（" + m.Groups[1].Value + " 个错误）。");
   if (Pre(s, "No se pudo ", out rest))
    return L4(lg, "Could not ", "Não foi possível ", "Impossible de ", "无法") +
     Fragments(rest, lg);
   if (Pre(s, "Error: ", out rest))
    return L4(lg, "Error: ", "Erro: ", "Erreur : ", "错误：") +
     Fragments(rest, lg);

   // Herramientas / conversor
   m = Rx(s, @"^Falta el conversor embebido (.+?) en el programa\.$");
   if (m.Success)
    return L4(lg,
     "The embedded converter " + m.Groups[1].Value + " is missing from the program.",
     "Falta o conversor embutido " + m.Groups[1].Value + " no programa.",
     "Le convertisseur intégré " + m.Groups[1].Value + " manque dans le programme.",
     "程序中缺少嵌入的转换器 " + m.Groups[1].Value + "。");
   if (Pre(s, "La herramienta tardó demasiado y se cortó: ", out rest))
    return L4(lg, "The tool took too long and was cut off: ",
     "A ferramenta demorou demais e foi cortada: ",
     "L'outil a pris trop de temps et a été interrompu : ",
     "工具耗时过长，已被终止：") + rest;
   m = Rx(s, @"^(.+?) falló \(código (\d+)\) y también la ruta aislada \(código (\d+)\): (.*)$");
   if (m.Success)
    return L4(lg,
     TIn(m.Groups[1].Value, lg) + " failed (code " + m.Groups[2].Value +
      ") and so did the isolated route (code " + m.Groups[3].Value + "): ",
     TIn(m.Groups[1].Value, lg) + " falhou (código " + m.Groups[2].Value +
      ") e também a rota isolada (código " + m.Groups[3].Value + "): ",
     TIn(m.Groups[1].Value, lg) + " a échoué (code " + m.Groups[2].Value +
      ") ainsi que la route isolée (code " + m.Groups[3].Value + ") : ",
     TIn(m.Groups[1].Value, lg) + " 失败（代码 " + m.Groups[2].Value +
      "），隔离路线也失败（代码 " + m.Groups[3].Value + "）：") +
     m.Groups[4].Value;
   m = Rx(s, @"^(.+?) falló \(código (\d+)\): (.*)$");
   if (m.Success)
    return L4(lg,
     TIn(m.Groups[1].Value, lg) + " failed (code " + m.Groups[2].Value + "): ",
     TIn(m.Groups[1].Value, lg) + " falhou (código " + m.Groups[2].Value + "): ",
     TIn(m.Groups[1].Value, lg) + " a échoué (code " + m.Groups[2].Value + ") : ",
     TIn(m.Groups[1].Value, lg) + " 失败（代码 " + m.Groups[2].Value + "）：") +
     m.Groups[3].Value;
   m = Rx(s, @"^No encontré la carpeta del juego GTA VI en launcher\.ini del runner; sin eso no puedo usar el donante (.+)\.$");
   if (m.Success)
    return L4(lg,
     "I did not find the GTA VI game folder in the runner's launcher.ini; without it I cannot use donor " + m.Groups[1].Value + ".",
     "Não encontrei a pasta do jogo GTA VI no launcher.ini do runner; sem isso não posso usar o doador " + m.Groups[1].Value + ".",
     "Je n'ai pas trouvé le dossier du jeu GTA VI dans le launcher.ini du runner ; sans cela je ne peux pas utiliser le donneur " + m.Groups[1].Value + ".",
     "在运行器的 launcher.ini 中未找到 GTA VI 游戏文件夹；没有它就无法使用供体 " + m.Groups[1].Value + "。");
   m = Rx(s, @"^No encontré el donante (.+?)\.zft en los archivos del juego\.$");
   if (m.Success)
    return L4(lg,
     "I did not find donor " + m.Groups[1].Value + ".zft in the game files.",
     "Não encontrei o doador " + m.Groups[1].Value + ".zft nos arquivos do jogo.",
     "Je n'ai pas trouvé le donneur " + m.Groups[1].Value + ".zft dans les fichiers du jeu.",
     "在游戏文件中未找到供体 " + m.Groups[1].Value + ".zft。");
   m = Rx(s, @"^No se generó el GLB del donante (.+)\.$");
   if (m.Success)
    return L4(lg,
     "The donor GLB was not generated for " + m.Groups[1].Value + ".",
     "Não se gerou o GLB do doador " + m.Groups[1].Value + ".",
     "Le GLB du donneur " + m.Groups[1].Value + " n'a pas été généré.",
     "未生成供体 " + m.Groups[1].Value + " 的 GLB。");
   m = Rx(s, @"^El conversor no generó \.zft del donante (.+)\.$");
   if (m.Success)
    return L4(lg,
     "The converter generated no .zft for donor " + m.Groups[1].Value + ".",
     "O conversor não gerou .zft do doador " + m.Groups[1].Value + ".",
     "Le convertisseur n'a généré aucun .zft pour le donneur " + m.Groups[1].Value + ".",
     "转换器未为供体 " + m.Groups[1].Value + " 生成 .zft。");
   m = Rx(s, @"^vicerpf no generó archivos \.zft para (.+)\.$");
   if (m.Success)
    return L4(lg,
     "vicerpf generated no .zft files for " + m.Groups[1].Value + ".",
     "vicerpf não gerou arquivos .zft para " + m.Groups[1].Value + ".",
     "vicerpf n'a généré aucun fichier .zft pour " + m.Groups[1].Value + ".",
     "vicerpf 未为 " + m.Groups[1].Value + " 生成 .zft 文件。");
   m = Rx(s, @"^vicerpf instaló el registro pero no apareció mods\\loose\\(.+?)\\stream; revisá Mods instalados antes de probar en el juego\.$");
   if (m.Success)
    return L4(lg,
     "vicerpf installed the registry but mods\\loose\\" + m.Groups[1].Value +
      "\\stream did not appear; check Installed mods before trying in game.",
     "vicerpf instalou o registro mas não apareceu mods\\loose\\" + m.Groups[1].Value +
      "\\stream; revise Mods instalados antes de provar no jogo.",
     "vicerpf a installé le registre mais mods\\loose\\" + m.Groups[1].Value +
      "\\stream n'est pas apparu ; vérifiez Mods installés avant d'essayer en jeu.",
     "vicerpf 已安装注册表，但 mods\\loose\\" + m.Groups[1].Value +
      "\\stream 未出现；进游戏前请查看“已安装模组”。");

   // Lineas de log de conversion
   m = Rx(s, @"^Loose: (\d+) instalados, (\d+) salteados, (\d+) errores, ([\d.,]+) MB en ([\d.,]+) s$");
   if (m.Success)
    return "Loose: " + m.Groups[1].Value +
     L4(lg, " installed, ", " instalados, ", " installés, ", " 已安装，") +
     m.Groups[2].Value +
     L4(lg, " skipped, ", " pulados, ", " ignorés, ", " 已跳过，") +
     m.Groups[3].Value +
     L4(lg, " errors, ", " erros, ", " erreurs, ", " 个错误，") +
     m.Groups[4].Value + " MB" +
     L4(lg, " in ", " em ", " en ", "，用时 ") + m.Groups[5].Value + " s";
   m = Rx(s, @"^Loose instalado: (\d+) \.zft, ([\d.,]+) MB en (.+)$");
   if (m.Success)
    return L4(lg, "Loose installed: ", "Loose instalado: ",
     "Loose installé : ", "Loose 已安装：") + m.Groups[1].Value + " .zft, " +
     m.Groups[2].Value + " MB" +
     L4(lg, " at ", " em ", " dans ", "，位于 ") + m.Groups[3].Value;
   m = Rx(s, @"^Registrando addon (.+?) sobre donante (.+?)…$");
   if (m.Success)
    return L4(lg, "Registering addon ", "Registrando addon ",
     "Enregistrement de l'addon ", "正在注册 addon ") + m.Groups[1].Value +
     L4(lg, " on donor ", " sobre doador ", " sur le donneur ", "，供体 ") +
     m.Groups[2].Value + "…";
   m = Rx(s, @"^Convirtiendo carrocería GTA V a \.zft sobre donante (.+?)…$");
   if (m.Success)
    return L4(lg, "Converting GTA V body to .zft on donor ",
     "Convertendo carroceria GTA V para .zft sobre doador ",
     "Conversion de la carrosserie GTA V en .zft sur le donneur ",
     "正在将 GTA V 车身转换为 .zft，供体 ") + m.Groups[1].Value + "…";
   m = Rx(s, @"^Separando carrocería/materiales sobre el donante (.+?)…$");
   if (m.Success)
    return L4(lg, "Splitting body/materials on donor ",
     "Separando carroceria/materiais sobre o doador ",
     "Séparation carrosserie/matériaux sur le donneur ",
     "正在分离车身/材质，供体 ") + m.Groups[1].Value + "…";
   m = Rx(s, @"^Convirtiendo ropa/ped GTA V a ped addon (.+?)…$");
   if (m.Success)
    return L4(lg, "Converting GTA V clothing/ped to ped addon ",
     "Convertendo roupa/ped GTA V para ped addon ",
     "Conversion vêtements/ped GTA V en ped addon ",
     "正在将 GTA V 服装/ped 转换为 ped addon ") + m.Groups[1].Value + "…";
   m = Rx(s, @"^Convirtiendo mapa GTA V a lugar addon (.+?) en (.+?)…$");
   if (m.Success)
    return L4(lg, "Converting GTA V map to addon place ",
     "Convertendo mapa GTA V para lugar addon ",
     "Conversion de la carte GTA V en lieu addon ",
     "正在将 GTA V 地图转换为 addon 地点 ") + m.Groups[1].Value +
     L4(lg, " at ", " em ", " à ", "，位置 ") + m.Groups[2].Value + "…";
   m = Rx(s, @"^Generando manifiesto del paquete (.+?)…$");
   if (m.Success)
    return L4(lg, "Generating package manifest ", "Gerando manifesto do pacote ",
     "Génération du manifeste du paquet ", "正在生成包清单 ") +
     m.Groups[1].Value + "…";
   m = Rx(s, @"^Chequeando el paquete (.+?)…$");
   if (m.Success)
    return L4(lg, "Checking package ", "Verificando o pacote ",
     "Vérification du paquet ", "正在检查包 ") + m.Groups[1].Value + "…";
   m = Rx(s, @"^Instalando paquete (.+?) en el runner \(puede tardar minutos; sin tocar levels\.rpf original\)…$");
   if (m.Success)
    return L4(lg, "Installing package ", "Instalando pacote ",
     "Installation du paquet ", "正在安装包 ") + m.Groups[1].Value +
     L4(lg, " in the runner (it can take minutes; without touching the original tus archivos originales)…",
      " no runner (pode demorar minutos; sem tocar o tus archivos originales original)…",
      " dans le runner (cela peut prendre des minutes ; sans toucher le tus archivos originales original)…",
      " 到运行器（可能需要几分钟；不触碰原始 tus archivos originales）…");
   m = Rx(s, @"^Preparando (\d+) triángulos…$");
   if (m.Success)
    return L4(lg, "Preparing ", "Preparando ", "Préparation de ", "正在准备 ") +
     m.Groups[1].Value +
     L4(lg, " triangles…", " triângulos…", " triangles…", " 个三角形…");
   m = Rx(s, @"^Modelo intermedio listo en ([\d.,]+) s; sigo solo hasta \.zft…$");
   if (m.Success)
    return L4(lg,
     "Intermediate model ready in " + m.Groups[1].Value + " s; continuing alone to .zft…",
     "Modelo intermediário pronto em " + m.Groups[1].Value + " s; sigo sozinho até .zft…",
     "Modèle intermédiaire prêt en " + m.Groups[1].Value + " s ; je continue seul jusqu'au .zft…",
     "中间模型已在 " + m.Groups[1].Value + " 秒内准备好；继续自动生成 .zft…");

   return null;
  }

  static string Rep(string s, string lg, string es, string en, string pt, string fr, string zh)
  {
   if (s.IndexOf(es) < 0) return s;
   return s.Replace(es, L4(lg, en, pt, fr, zh));
  }

  static string Fragments(string s, string lg)
  {
   s = Rep(s, lg, "\r\n\r\nNo afirmo que haya quedado instalado; revisá Mods instalados y el INFORME.txt de la etapa. No se tocó tus archivos originales.", "\r\n\r\nI do not claim it ended up installed; check Installed mods and the stage INFORME.txt. tus archivos originales was not touched.", "\r\n\r\nNão afirmo que tenha ficado instalado; revise Mods instalados e o INFORME.txt da etapa. tus archivos originales não foi tocado.", "\r\n\r\nJe n'affirme pas qu'il soit installé ; vérifiez Mods installés et le INFORME.txt de l'étape. tus archivos originales n'a pas été touché.", "\r\n\r\n我不声称它已安装；请查看“已安装模组”和阶段的 INFORME.txt。未触碰 tus archivos originales。");
   s = Rep(s, lg, "\r\n\r\nNo afirmo que haya quedado instalada; revisá Mods instalados y el INFORME.txt de la etapa. No se tocó tus archivos originales.", "\r\n\r\nI do not claim it ended up installed; check Installed mods and the stage INFORME.txt. tus archivos originales was not touched.", "\r\n\r\nNão afirmo que tenha ficado instalada; revise Mods instalados e o INFORME.txt da etapa. tus archivos originales não foi tocado.", "\r\n\r\nJe n'affirme pas qu'elle soit installée ; vérifiez Mods installés et le INFORME.txt de l'étape. tus archivos originales n'a pas été touché.", "\r\n\r\n我不声称它已安装；请查看“已安装模组”和阶段的 INFORME.txt。未触碰 tus archivos originales。");
   s = Rep(s, lg, "\r\n\r\nOjo honesto: vicerpf usa esqueleto/materiales/ruedas/colisión de un donante interno (banshee/zion2/boxville según tamaño) y la pintura puede quedar de un solo color sin insignias/diales.", "\r\n\r\nHonest note: vicerpf uses skeleton/materials/wheels/collision from an internal donor (banshee/zion2/boxville by size) and the paint may end up a single color without badges/dials.", "\r\n\r\nAviso honesto: vicerpf usa esqueleto/materiais/rodas/colisão de um doador interno (banshee/zion2/boxville conforme o tamanho) e a pintura pode ficar de uma só cor sem emblemas/mostradores.", "\r\n\r\nNote honnête : vicerpf utilise squelette/matériaux/roues/collision d'un donneur interne (banshee/zion2/boxville selon la taille) et la peinture peut rester d'une seule couleur sans badges/cadrans.", "\r\n\r\n诚实说明：vicerpf 使用内部供体（按尺寸为 banshee/zion2/boxville）的骨骼/材质/车轮/碰撞，涂装可能变成单色且没有徽标/仪表。");
   s = Rep(s, lg, "\r\n\r\nOjo honesto: la carrocería va sobre el esqueleto del donante ", "\r\n\r\nHonest note: the body goes on the donor skeleton ", "\r\n\r\nAviso honesto: a carroceria vai sobre o esqueleto do doador ", "\r\n\r\nNote honnête : la carrosserie va sur le squelette du donneur ", "\r\n\r\n诚实说明：车身使用供体骨骼 ");
   s = Rep(s, lg, "; ruedas, colisión, manejo, sonido y acabados salen del donante, y las texturas propias pueden no transferirse completas.", "; wheels, collision, handling, sound and finishes come from the donor, and its own textures may not transfer completely.", "; rodas, colisão, dirigibilidade, som e acabamentos saem do doador, e as texturas próprias podem não se transferir completas.", "; roues, collision, conduite, son et finitions viennent du donneur, et ses propres textures peuvent ne pas se transférer complètement.", "；车轮、碰撞、操控、声音和饰面来自供体，其自身纹理可能无法完整转移。");
   s = Rep(s, lg, "Qué sigue: reiniciá el runner y spawnealo con tu trainer (Menyoo o Kerosene) por nombre o hash: ", "What's next: restart the runner and spawn it with your trainer (Menyoo or Kerosene) by name or hash: ", "O que segue: reinicie o runner e faça spawn com seu trainer (Menyoo ou Kerosene) por nome ou hash: ", "Et ensuite : redémarrez le runner et spawnez-le avec votre trainer (Menyoo ou Kerosene) par nom ou hash : ", "接下来：重启运行器，并用修改器（Menyoo 或 Kerosene）按名称或哈希生成它：");
   s = Rep(s, lg, "Qué sigue: reiniciá el runner y andá a ese punto del mapa. Si queda flotando o enterrado, reinstalalo confirmando otro punto: el punto inicial es solo un punto de partida.", "What's next: restart the runner and go to that map point. If it ends up floating or buried, reinstall it confirming another point: the initial point is only a starting point.", "O que segue: reinicie o runner e vá a esse ponto do mapa. Se ficar flutuando ou enterrado, reinstale confirmando outro ponto: o ponto inicial é só um ponto de partida.", "Et ensuite : redémarrez le runner et allez à ce point de la carte. S'il flotte ou est enterré, réinstallez-le en confirmant un autre point : le point initial n'est qu'un point de départ.", "接下来：重启运行器并前往该地图点。如果它悬空或被埋住，请确认另一个点重新安装：初始点只是起点。");
   s = Rep(s, lg, "Qué sigue: reiniciá el runner y spawneá/elegí el ped ", "What's next: restart the runner and spawn/choose the ped ", "O que segue: reinicie o runner e faça spawn/escolha o ped ", "Et ensuite : redémarrez le runner et spawnez/choisissez le ped ", "接下来：重启运行器并生成/选择 ped ");
   s = Rep(s, lg, " por nombre/hash. Las prendas con variantes toman la de número más bajo de cada tipo; no se promete una pestaña propia en el armario.", " by name/hash. Garments with variants take the lowest-numbered one of each type; no tab of its own in the wardrobe is promised.", " por nome/hash. As peças com variantes tomam a de número mais baixo de cada tipo; não se promete uma aba própria no armário.", " par nom/hash. Les vêtements avec variantes prennent le numéro le plus bas de chaque type ; aucun onglet propre dans la garde-robe n'est promis.", " 按名称/哈希。带变体的衣物会取每种类型编号最低的；不承诺在衣柜中有专属标签页。");
   s = Rep(s, lg, "Buscá la prenda/ped en el trainer o el armario según cómo lo exponga el juego; no se promete una pestaña propia.", "Look for the garment/ped in the trainer or the wardrobe depending on how the game exposes it; no tab of its own is promised.", "Procure a peça/ped no trainer ou no armário conforme o jogo o exponha; não se promete uma aba própria.", "Cherchez le vêtement/ped dans le trainer ou la garde-robe selon la façon dont le jeu l'expose ; aucun onglet propre n'est promis.", "根据游戏的呈现方式，在修改器或衣柜中查找衣物/ped；不承诺有专属标签页。");
   s = Rep(s, lg, "El lugar nuevo queda donde lo puso el paquete; si no lo ves, revisá Mods instalados y el INFORME.txt.", "The new place stays where the package put it; if you don't see it, check Installed mods and the INFORME.txt.", "O lugar novo fica onde o pacote o colocou; se não o vir, revise Mods instalados e o INFORME.txt.", "Le nouveau lieu reste où le paquet l'a mis ; si vous ne le voyez pas, vérifiez Mods installés et le INFORME.txt.", "新地点位于包放置的位置；如果看不到，请查看“已安装模组”和 INFORME.txt。");
   s = Rep(s, lg, "El vinilo va sobre cualquier auto: elegilo en el taller/trainer según el slot que trae el paquete.", "The vinyl goes on any car: choose it in the workshop/trainer according to the slot the package brings.", "O vinil vai em qualquer carro: escolha-o na oficina/trainer conforme o slot que o pacote traz.", "Le vinyle va sur n'importe quelle voiture : choisissez-le dans l'atelier/trainer selon le slot du paquet.", "贴纸可用于任何车辆：根据包带来的槽位，在改装店/修改器中选择它。");
   s = Rep(s, lg, "Revisá Mods instalados para verlo en su categoría.", "Check Installed mods to see it in its category.", "Revise Mods instalados para vê-lo na sua categoria.", "Vérifiez Mods installés pour le voir dans sa catégorie.", "查看“已安装模组”以在其类别中看到它。");
   s = Rep(s, lg, "Qué sigue: reiniciá el runner. No necesita trainer: el ", "What's next: restart the runner. It needs no trainer: the ", "O que segue: reinicie o runner. Não precisa de trainer: o ", "Et ensuite : redémarrez le runner. Pas besoin de trainer : la ", "接下来：重启运行器。无需修改器：");
   s = Rep(s, lg, " aparece en el tráfico viéndose como este mod. Desactivándolo en Mods instalados vuelve el original.", " appears in traffic looking like this mod. Disabling it in Installed mods brings the original back.", " aparece no tráfego parecendo este mod. Desativando em Mods instalados volta o original.", " apparaît dans la circulation avec l'apparence de ce mod. La désactiver dans Mods installés ramène l'originale.", " 会以此模组的外观出现在交通中。在“已安装模组”中禁用它可恢复原车。");
   s = Rep(s, lg, ". El addon no aparece en el tráfico ni crea una pestaña propia en el trainer todavía.", ". The addon does not appear in traffic nor create a tab of its own in the trainer yet.", ". O addon não aparece no tráfego nem cria uma aba própria no trainer ainda.", ". L'addon n'apparaît pas dans la circulation et ne crée pas encore d'onglet propre dans le trainer.", "。Addon 不会出现在交通中，也尚不会在修改器中创建专属标签页。");
   s = Rep(s, lg, " Trainer detectado en tu runner: ", " Trainer detected in your runner: ", " Trainer detectado no seu runner: ", " Trainer détecté dans votre runner : ", " 在你的运行器中检测到修改器：");
   s = Rep(s, lg, " Ojo: no detecté trainer en tu runner, así que todavía no lo vas a poder spawnear.", " Note: I detected no trainer in your runner, so you won't be able to spawn it yet.", " Atenção: não detectei trainer no seu runner, então ainda não poderá fazer spawn.", " Attention : je n'ai détecté aucun trainer dans votre runner, vous ne pourrez donc pas encore le spawner.", " 注意：在你的运行器中未检测到修改器，因此暂时无法生成它。");
   s = Rep(s, lg, " (no detecté trainer en tu runner)", " (I detected no trainer in your runner)", " (não detectei trainer no seu runner)", " (je n'ai détecté aucun trainer dans votre runner)", "（在你的运行器中未检测到修改器）");
   s = Rep(s, lg, " con tu trainer", " with your trainer", " com seu trainer", " avec votre trainer", " 用你的修改器");
   s = Rep(s, lg, "Qué sigue: reiniciá el runner. ", "What's next: restart the runner. ", "O que segue: reinicie o runner. ", "Et ensuite : redémarrez le runner. ", "接下来：重启运行器。");
   s = Rep(s, lg, "Qué sigue: reiniciá el runner", "What's next: restart the runner", "O que segue: reinicie o runner", "Et ensuite : redémarrez le runner", "接下来：重启运行器");
   s = Rep(s, lg, "✗  Runner: no lo detecté. Tocá «Elegir runner…» y seleccioná su carpeta\r\n     (Clancy, Victory, Vodka o el que uses; la que contiene mods).", "✗  Runner: I did not detect it. Click “Choose runner…” and select its folder\r\n     (Clancy, VIctory, Vodka, LMB or whichever you use; the one containing mods).", "✗  Runner: não o detectei. Clique em «Escolher runner…» e selecione sua pasta\r\n     (Clancy, Victory, Vodka ou o que você usar; a que contém mods).", "✗  Runner : je ne l'ai pas détecté. Cliquez sur « Choisir le runner… » et sélectionnez son dossier\r\n     (Clancy, Victory, Vodka ou celui que vous utilisez ; celui qui contient mods).", "✗  运行器：未检测到。点击“选择运行器…”并选择其文件夹\r\n     （Clancy、Victory、Vodka 或你使用的；包含 mods 的那个）。");
   s = Rep(s, lg, "✓  Loader loose listo (vicerpf_mods.dll + carpeta loose).", "✓  Loose loader ready (vicerpf_mods.dll + loose folder).", "✓  Loader loose pronto (vicerpf_mods.dll + pasta loose).", "✓  Loader loose prêt (vicerpf_mods.dll + dossier loose).", "✓  Loose 加载器就绪（vicerpf_mods.dll + loose 文件夹）。");
   s = Rep(s, lg, ".\r\n     Tocá «Instalar loader loose»: se copia a mods y se crea mods\\loose.\r\n     Sin esto no se pueden instalar mods loose. tus archivos originales no se toca.", ".\r\n     Click “Install loose loader”: it is copied to mods and mods\\loose is created.\r\n     Without this, loose mods cannot be installed. tus archivos originales is not touched.", ".\r\n     Clique em «Instalar loader loose»: copia-se para mods e cria-se mods\\loose.\r\n     Sem isso não se podem instalar mods loose. tus archivos originales não se toca.", ".\r\n     Cliquez sur « Installer le loader loose » : il est copié dans mods et mods\\loose est créé.\r\n     Sans cela, les mods loose ne peuvent pas être installés. tus archivos originales n'est pas touché.", "。\r\n     点击“安装 loose 加载器”：它会被复制到 mods 并创建 mods\\loose。\r\n     没有它就无法安装 loose 模组。不会触碰 tus archivos originales。");
   s = Rep(s, lg, "•  Loader loose: se chequea después de elegir el runner.", "•  Loose loader: checked after choosing the runner.", "•  Loader loose: verifica-se depois de escolher o runner.", "•  Loader loose : vérifié après le choix du runner.", "•  Loose 加载器：选择运行器后检查。");
   s = Rep(s, lg, "•  Trainer: no detecté Menyoo ni Kerosene. El reemplazo anda igual;\r\n     el addon lo necesita para spawnear.", "•  Trainer: I detected neither Menyoo nor Kerosene. Replace works anyway;\r\n     the addon needs it to spawn.", "•  Trainer: não detectei Menyoo nem Kerosene. A substituição funciona igual;\r\n     o addon precisa dele para spawn.", "•  Trainer : je n'ai détecté ni Menyoo ni Kerosene. Le remplacement fonctionne quand même ;\r\n     l'addon en a besoin pour spawner.", "•  修改器：未检测到 Menyoo 或 Kerosene。替换仍可使用；\r\n     addon 需要它来生成。");
   s = Rep(s, lg, "✓  Runner detectado: ", "✓  Runner detected: ", "✓  Runner detectado: ", "✓  Runner détecté : ", "✓  检测到运行器：");
   s = Rep(s, lg, "✗  Loader loose: falta ", "✗  Loose loader: missing ", "✗  Loader loose: falta ", "✗  Loader loose : il manque ", "✗  Loose 加载器：缺少 ");
   s = Rep(s, lg, "vicerpf_mods.dll y la carpeta loose", "vicerpf_mods.dll and the loose folder", "vicerpf_mods.dll e a pasta loose", "vicerpf_mods.dll et le dossier loose", "vicerpf_mods.dll 和 loose 文件夹");
   s = Rep(s, lg, "la carpeta loose", "the loose folder", "a pasta loose", "le dossier loose", "loose 文件夹");
   s = Rep(s, lg, "✓  Trainer detectado: ", "✓  Trainer detected: ", "✓  Trainer detectado: ", "✓  Trainer détecté : ", "✓  检测到修改器：");
   s = Rep(s, lg, " (para spawnear addons por nombre/hash).", " (to spawn addons by name/hash).", " (para spawn de addons por nome/hash).", " (pour spawner les addons par nom/hash).", "（按名称/哈希生成 addon）。");
   s = Rep(s, lg, "Solo trae plantilla de pintura (", "It only includes a paint template (", "Só traz modelo de pintura (", "Il ne contient qu'un gabarit de peinture (", "它只有涂装模板（");
   s = Rep(s, lg, "), no una foto del auto.", "), not a photo of the car.", "), não uma foto do carro.", "), pas une photo de la voiture.", "），没有车辆照片。");
   s = Rep(s, lg, " detectado como Assetto Corsa, pero no se encontró un .kn5 legible (puede estar encriptado por CSP). No se instaló nada.", " detected as Assetto Corsa, but no readable .kn5 was found (it may be CSP-encrypted). Nothing was installed.", " detectado como Assetto Corsa, mas não se encontrou um .kn5 legível (pode estar criptografado por CSP). Nada foi instalado.", " détecté comme Assetto Corsa, mais aucun .kn5 lisible trouvé (il peut être chiffré par CSP). Rien n'a été installé.", " 被检测为 Assetto Corsa，但未找到可读的 .kn5（可能被 CSP 加密）。没有安装任何东西。");
   s = Rep(s, lg, " detectado como BeamNG, sin modelo .dae legible para convertir. No se instaló nada.", " detected as BeamNG, with no readable .dae model to convert. Nothing was installed.", " detectado como BeamNG, sem modelo .dae legível para converter. Nada foi instalado.", " détecté comme BeamNG, sans modèle .dae lisible à convertir. Rien n'a été installé.", " 被检测为 BeamNG，没有可读的 .dae 模型可转换。没有安装任何东西。");
   s = Rep(s, lg, " detectado como GTA San Andreas, sin geometría legible en el .dff. No se instaló nada.", " detected as GTA San Andreas, with no readable geometry in the .dff. Nothing was installed.", " detectado como GTA San Andreas, sem geometria legível no .dff. Nada foi instalado.", " détecté comme GTA San Andreas, sans géométrie lisible dans le .dff. Rien n'a été installé.", " 被检测为 GTA San Andreas，.dff 中没有可读几何体。没有安装任何东西。");
   s = Rep(s, lg, " es de ", " is ", " é de ", " est de la catégorie ", " 属于 ");
   s = Rep(s, lg, " No se instaló nada.", " Nothing was installed.", " Nada foi instalado.", " Rien n'a été installé.", " 没有安装任何东西。");
   s = Rep(s, lg, "No se instaló nada.", "Nothing was installed.", "Nada foi instalado.", "Rien n'a été installé.", "没有安装任何东西。");
   s = Rep(s, lg, "No se tocó tus archivos originales.", "tus archivos originales was not touched.", "tus archivos originales não foi tocado.", "tus archivos originales n'a pas été touché.", "未触碰 tus archivos originales。");
   s = Rep(s, lg, "sin tocar tus archivos originales original", "without touching the original tus archivos originales", "sem tocar o tus archivos originales original", "sans toucher le tus archivos originales original", "不触碰原始 tus archivos originales");
   s = Rep(s, lg, "sin tocar tus archivos originales", "without touching tus archivos originales", "sem tocar tus archivos originales", "sans toucher tus archivos originales", "不触碰 tus archivos originales");
   s = Rep(s, lg, "Los que están en los archivos del juego no se desactivan desde acá.", "Those in the game files cannot be disabled from here.", "Os que estão nos arquivos do jogo não se desativam daqui.", "Ceux qui sont dans les fichiers du jeu ne se désactivent pas d'ici.", "游戏文件中的模组无法从这里禁用。");
   s = Rep(s, lg, "Modelo interno: ", "Internal model: ", "Modelo interno: ", "Modèle interne : ", "内部模型：");
   s = Rep(s, lg, "Reemplaza: ", "Replaces: ", "Substitui: ", "Remplace : ", "替换：");
   s = Rep(s, lg, "Puertas: ", "Doors: ", "Portas: ", "Portes : ", "车门：");
   s = Rep(s, lg, "  ·  Peso: ", "  ·  Weight: ", "  ·  Peso: ", "  ·  Poids : ", "  ·  重量：");
   s = Rep(s, lg, " puertas", " doors", " portas", " portes", " 扇门");
   s = Rep(s, lg, " archivos", " files", " arquivos", " fichiers", " 个文件");
   s = Rep(s, lg, "Modo: REEMPLAZO de ", "Mode: REPLACE ", "Modo: SUBSTITUIÇÃO de ", "Mode : REMPLACEMENT de ", "模式：替换 ");
   s = Rep(s, lg, " (el auto del juego se ve como este mod; se puede desactivar)", " (the game car looks like this mod; it can be disabled)", " (o carro do jogo fica como este mod; pode ser desativado)", " (la voiture du jeu ressemble à ce mod ; elle peut être désactivée)", "（游戏车辆会变成此模组的外观；可以禁用）");
   s = Rep(s, lg, "Modo: addon (", "Mode: addon (", "Modo: addon (", "Mode : addon (", "模式：addon（");
   s = Rep(s, lg, "), no reemplaza el modelo original ", "), does not replace the original model ", "), não substitui o modelo original ", "), ne remplace pas le modèle original ", "），不替换原始模型 ");
   s = Rep(s, lg, "Auto a reemplazar: ", "Car to replace: ", "Carro a substituir: ", "Voiture à remplacer : ", "要替换的车辆：");
   s = Rep(s, lg, "Donante sugerido/elegido: ", "Suggested/chosen donor: ", "Doador sugerido/escolhido: ", "Donneur suggéré/choisi : ", "建议/选择的供体：");
   s = Rep(s, lg, "Juego detectado: ", "Detected game: ", "Jogo detectado: ", "Jeu détecté : ", "检测到的游戏：");
   s = Rep(s, lg, "Categoría: ", "Category: ", "Categoria: ", "Catégorie : ", "类别：");
   s = Rep(s, lg, "Origen: ", "Source: ", "Origem: ", "Source : ", "来源：");
   s = Rep(s, lg, "Archivos: ", "Files: ", "Arquivos: ", "Fichiers : ", "文件：");
   s = Rep(s, lg, "Resultado: ", "Result: ", "Resultado: ", "Résultat : ", "结果：");
   s = Rep(s, lg, "Tiempo total: ", "Total time: ", "Tempo total: ", "Temps total : ", "总时间：");
   s = Rep(s, lg, "Instalación loose: ", "Loose install: ", "Instalação loose: ", "Installation loose : ", "Loose 安装：");
   s = Rep(s, lg, "Archivos .zft generados: ", ".zft files generated: ", "Arquivos .zft gerados: ", "Fichiers .zft générés : ", "生成的 .zft 文件：");
   s = Rep(s, lg, "Donante entry: ", "Donor entry: ", "Entry do doador: ", "Entrée du donneur : ", "供体条目：");
   s = Rep(s, lg, "GLB intermedio: ", "Intermediate GLB: ", "GLB intermediário: ", "GLB intermédiaire : ", "中间 GLB：");
   s = Rep(s, lg, "Error de conversión automática: ", "Automatic conversion error: ", "Erro de conversão automática: ", "Erreur de conversion automatique : ", "自动转换错误：");
   s = Rep(s, lg, "Error de paquete: ", "Package error: ", "Erro de pacote: ", "Erreur de paquet : ", "包错误：");
   s = Rep(s, lg, "Error de ropa: ", "Clothing error: ", "Erro de roupa: ", "Erreur de vêtements : ", "服装错误：");
   s = Rep(s, lg, "Error de mapa: ", "Map error: ", "Erro de mapa: ", "Erreur de carte : ", "地图错误：");
   s = Rep(s, lg, "Aviso BOM: ", "BOM warning: ", "Aviso BOM: ", "Avertissement BOM : ", "BOM 警告：");
   s = Rep(s, lg, "BOM mods.json corregido, respaldo ", "mods.json BOM fixed, backup ", "BOM do mods.json corrigido, backup ", "BOM de mods.json corrigé, sauvegarde ", "mods.json BOM 已修复，备份 ");
   s = Rep(s, lg, "Registro vicerpf: saqué el BOM que vicerpf 0.11 no lee; respaldo en ", "vicerpf registry: I removed the BOM vicerpf 0.11 cannot read; backup at ", "Registro vicerpf: tirei o BOM que o vicerpf 0.11 não lê; backup em ", "Registre vicerpf : j'ai retiré le BOM que vicerpf 0.11 ne lit pas ; sauvegarde dans ", "vicerpf 注册表：已移除 vicerpf 0.11 无法读取的 BOM；备份于 ");
   s = Rep(s, lg, "Staging: conservo addons Focus VI ya instalados: ", "Staging: keeping already installed Focus VI addons: ", "Staging: conservo addons Focus VI já instalados: ", "Staging : je conserve les addons Focus VI déjà installés : ", "Staging：保留已安装的 Focus VI addon：");
   s = Rep(s, lg, "Addon fusionado sin reconstruir los mods legados. Respaldo previo en ", "Addon merged without rebuilding legacy mods. Previous backup at ", "Addon fusionado sem reconstruir os mods legados. Backup prévio em ", "Addon fusionné sans reconstruire les mods hérités. Sauvegarde précédente dans ", "Addon 已合并，未重建旧模组。先前备份于 ");
   s = Rep(s, lg, "Fusion aislada OK. Respaldo previo: ", "Isolated merge OK. Previous backup: ", "Fusão isolada OK. Backup prévio: ", "Fusion isolée OK. Sauvegarde précédente : ", "隔离合并成功。先前备份：");
   s = Rep(s, lg, " instalado con Focus VI Mod Loader", " installed with Focus VI Mod Loader", " instalado com Focus VI Mod Loader", " installé avec Focus VI Mod Loader", " 使用 Focus VI Mod Loader 安装");
   s = Rep(s, lg, " en el runner (puede tardar minutos; sin tocar tus archivos originales original)…", " in the runner (it can take minutes; without touching the original tus archivos originales)…", " no runner (pode demorar minutos; sem tocar o tus archivos originales original)…", " dans le runner (cela peut prendre des minutes ; sans toucher le tus archivos originales original)…", " 在运行器中（可能需要几分钟；不触碰原始 tus archivos originales）…");
   s = Rep(s, lg, " en el runner (sin tocar tus archivos originales original).", " in the runner (without touching the original tus archivos originales).", " no runner (sem tocar o tus archivos originales original).", " dans le runner (sans toucher le tus archivos originales original).", " 在运行器中（不触碰原始 tus archivos originales）。");
   s = Rep(s, lg, "  ·  Vehículos\r\n", "  ·  Vehicles\r\n", "  ·  Veículos\r\n", "  ·  Véhicules\r\n", "  ·  车辆\r\n");
   s = Rep(s, lg, "Vehículos · ", "Vehicles · ", "Veículos · ", "Véhicules · ", "车辆 · ");
   s = Rep(s, lg, "de Vehículos ", "of Vehicles ", "de Veículos ", "de Véhicules ", "的车辆 ");
   s = Rep(s, lg, "  ·  Ropa\r\n", "  ·  Clothing\r\n", "  ·  Roupas\r\n", "  ·  Vêtements\r\n", "  ·  服装\r\n");
   s = Rep(s, lg, "Ropa · ", "Clothing · ", "Roupas · ", "Vêtements · ", "服装 · ");
   s = Rep(s, lg, "de Ropa ", "of Clothing ", "de Roupas ", "de Vêtements ", "的服装 ");
   s = Rep(s, lg, "  ·  Mapas\r\n", "  ·  Maps\r\n", "  ·  Mapas\r\n", "  ·  Cartes\r\n", "  ·  地图\r\n");
   s = Rep(s, lg, "Mapas · ", "Maps · ", "Mapas · ", "Cartes · ", "地图 · ");
   s = Rep(s, lg, "de Mapas ", "of Maps ", "de Mapas ", "de Cartes ", "的地图 ");
   s = Rep(s, lg, "  ·  Vinilos\r\n", "  ·  Vinyls\r\n", "  ·  Vinilos\r\n", "  ·  Vinyles\r\n", "  ·  贴纸\r\n");
   s = Rep(s, lg, "Vinilos · ", "Vinyls · ", "Vinilos · ", "Vinyles · ", "贴纸 · ");
   s = Rep(s, lg, "de Vinilos ", "of Vinyls ", "de Vinilos ", "de Vinyles ", "的贴纸 ");
   s = Rep(s, lg, "  ·  Otros\r\n", "  ·  Others\r\n", "  ·  Outros\r\n", "  ·  Autres\r\n", "  ·  其他\r\n");
   s = Rep(s, lg, "Otros · ", "Others · ", "Outros · ", "Autres · ", "其他 · ");
   s = Rep(s, lg, "de Otros ", "of Others ", "de Outros ", "de Autres ", "的其他 ");
   s = Rep(s, lg, "Convertir e instalar", "Convert and install", "Converter e instalar", "Convertir et installer", "转换并安装");
   s = Rep(s, lg, "Convertir e instalar (addon)", "Convert and install (addon)", "Converter e instalar (addon)", "Convertir et installer (addon)", "转换并安装（addon）");
   s = Rep(s, lg, "Convertir e instalar (reemplazo)", "Convert and install (replace)", "Converter e instalar (substituição)", "Convertir et installer (remplacement)", "转换并安装（替换）");
   s = Rep(s, lg, "Instalar en el runner", "Install in the runner", "Instalar no runner", "Installer dans le runner", "安装到运行器");
   s = Rep(s, lg, "Instalar paquete", "Install package", "Instalar pacote", "Installer le paquet", "安装包");
   s = Rep(s, lg, "Instalar ropa (addon)", "Install clothing (addon)", "Instalar roupa (addon)", "Installer les vêtements (addon)", "安装服装（addon）");
   s = Rep(s, lg, "Instalar mapa (addon)", "Install map (addon)", "Instalar mapa (addon)", "Installer la carte (addon)", "安装地图（addon）");
   s = Rep(s, lg, "Instalar vinilo", "Install vinyl", "Instalar vinil", "Installer le vinyle", "安装贴纸");
   s = Rep(s, lg, "Informar (falta estructura)", "Report (structure missing)", "Informar (falta estrutura)", "Rapport (structure manquante)", "报告（缺少结构）");
   s = Rep(s, lg, "Informar (sin modelo convertible)", "Report (no convertible model)", "Informar (sem modelo conversível)", "Rapport (aucun modèle convertible)", "报告（无可转换模型）");
   s = Rep(s, lg, "Informar (todavía no instala)", "Report (does not install yet)", "Informar (ainda não instala)", "Rapport (n'installe pas encore)", "报告（尚不安装）");
   s = Rep(s, lg, "Informar", "Report", "Informar", "Rapport", "报告");
   s = Rep(s, lg, "Paquete GTA VI (vicerpf)", "GTA VI package (vicerpf)", "Pacote GTA VI (vicerpf)", "Paquet GTA VI (vicerpf)", "GTA VI 包（vicerpf）");
   s = Rep(s, lg, "GTA V (mapa .ymap/.ytyp)", "GTA V (map .ymap/.ytyp)", "GTA V (mapa .ymap/.ytyp)", "GTA V (carte .ymap/.ytyp)", "GTA V（地图 .ymap/.ytyp）");
   s = Rep(s, lg, "GTA V (ropa/ped .ydd)", "GTA V (clothing/ped .ydd)", "GTA V (roupa/ped .ydd)", "GTA V (vêtements/ped .ydd)", "GTA V（服装/ped .ydd）");
   s = Rep(s, lg, "Instalar loader loose", "Install loose loader", "Instalar loader loose", "Installer le loader loose", "安装 loose 加载器");
   return s;
  }
  // ---- Aplicar a un arbol de controles ----
  public static void Apply(Control root)
  {
   if (root == null) return;
   Ensure();
   ApplyOne(root);
   foreach (Control c in root.Controls) Apply(c);
  }

  static void ApplyOne(Control c)
  {
   if (c.AccessibleDescription == "__notranslate__") return;
   ChipPanel chip = c as ChipPanel;
   if (chip != null)
   {
    if (chip.Logo == null)
    {
     string orig = OriginalFor(chip.AccessibleDescription, chip.Caption);
     if (orig != null && orig.Length > 0)
     {
      chip.AccessibleDescription = "focusvi-es:" + orig;
      string tr = T(orig);
      if (tr != chip.Caption) { chip.Caption = tr; chip.Invalidate(); }
     }
    }
    return;
   }
   if (c is TextBox || c is ListBox || c is ComboBox) return;
   string cur = c.Text;
   if (cur == null) cur = "";
   string orig2 = OriginalFor(c.AccessibleDescription, cur);
   if (orig2 == null || orig2.Length == 0) return;
   c.AccessibleDescription = "focusvi-es:" + orig2;
   string tr2 = T(orig2);
   if (tr2 != cur) { c.Text = tr2; c.Invalidate(); }
  }

  // Original espanol de un texto visible: el guardado, salvo que el texto
  // actual haya cambiado desde afuera y no sea ni el original ni ninguna
  // de sus traducciones (entonces el texto nuevo pasa a ser el original).
  // Sin guardado: si el texto ya viene traducido (creado con I18n.T) se
  // busca su clave espanola en los diccionarios.
  static string OriginalFor(string desc, string cur)
  {
   if (cur == null) cur = "";
   if (desc != null && desc.StartsWith("focusvi-es:"))
   {
    string orig = desc.Substring(11);
    if (cur == orig) return orig;
    if (cur == T(orig)) return orig;
    string[] codes = new string[] { "en", "pt", "fr", "zh" };
    foreach (string code in codes)
     if (TIn(orig, code) == cur) return orig;
    return cur;
   }
   if (cur.Length == 0) return cur;
   Ensure();
   if (dictEn.ContainsKey(cur)) return cur;
   Dictionary<string,string>[] dicts =
    new Dictionary<string,string>[] { dictEn, dictPt, dictFr, dictZh };
   foreach (Dictionary<string,string> d in dicts)
    foreach (KeyValuePair<string,string> kv in d)
     if (kv.Value == cur) return kv.Key;
   return cur;
  }
 }

 // Banderita de idioma con la bandera real de cada pais, dibujada
 // vectorialmente (sin emoji ni imagenes externas): Espana, EE. UU.,
 // Brasil, Francia y China, cada una con su proporcion oficial.
 // Borde dorado si esta seleccionada o con el mouse encima.
 class FlagButton : Control
 {
  public string LangCode = "es";
  bool selected = false;
  bool hover = false;

  public bool Selected
  {
   get { return selected; }
   set { selected = value; Invalidate(); }
  }

  public FlagButton()
  {
   DoubleBuffered = true;
   Cursor = Cursors.Hand;
   SetStyle(ControlStyles.SupportsTransparentBackColor, true);
   BackColor = Color.Transparent;
   MouseEnter += delegate(object s, EventArgs e) { hover = true; Invalidate(); };
   MouseLeave += delegate(object s, EventArgs e) { hover = false; Invalidate(); };
  }

  protected override void OnResize(EventArgs e)
  {
   base.OnResize(e);
   Invalidate();
  }

  static GraphicsPath RoundPath(Rectangle r, int rad)
  {
   int d = Math.Max(2, rad * 2);
   GraphicsPath p = new GraphicsPath();
   p.AddArc(r.X, r.Y, d, d, 180, 90);
   p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
   p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
   p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
   p.CloseFigure();
   return p;
  }

  static void Fill(Graphics g, Color c, float x, float y, float w, float h)
  {
   using (SolidBrush b = new SolidBrush(c)) g.FillRectangle(b, x, y, w, h);
  }

  static void Dot(Graphics g, Color c, float cx, float cy, float r)
  {
   using (SolidBrush b = new SolidBrush(c))
    g.FillEllipse(b, cx - r, cy - r, r * 2, r * 2);
  }

  // Estrella de cinco puntas; rotDeg=0 deja una punta hacia arriba.
  static void Star(Graphics g, Color c, float cx, float cy, float r, float rotDeg)
  {
   PointF[] pts = new PointF[10];
   for (int i = 0; i < 10; i++)
   {
    double ang = (-90 + rotDeg + i * 36) * Math.PI / 180.0;
    float rad = i % 2 == 0 ? r : r * 0.382f;
    pts[i] = new PointF(cx + (float)(Math.Cos(ang) * rad),
     cy + (float)(Math.Sin(ang) * rad));
   }
   using (SolidBrush b = new SolidBrush(c)) g.FillPolygon(b, pts);
  }

  float FlagRatio()
  {
   string code = LangCode == null ? "" : LangCode.ToLower();
   if (code == "en") return 1.9f;          // EE. UU. 19:10
   if (code == "pt") return 10f / 7f;      // Brasil 10:7
   return 1.5f;                            // Espana, Francia, China 3:2
  }

  Rectangle FlagRect()
  {
   Rectangle box = new Rectangle(2, 2, Math.Max(4, Width - 5),
    Math.Max(4, Height - 5));
   float ratio = FlagRatio();
   int w = box.Width;
   int h = (int)Math.Round(w / ratio);
   if (h > box.Height) { h = box.Height; w = (int)Math.Round(h * ratio); }
   return new Rectangle(box.X + (box.Width - w) / 2,
    box.Y + (box.Height - h) / 2, w, h);
  }

  void DrawSpain(Graphics g, float x, float y, float w, float h)
  {
   Color red = Color.FromArgb(170, 21, 27);      // rojo bandera
   Color yellow = Color.FromArgb(241, 191, 0);   // amarillo gualda
   Fill(g, red, x, y, w, h);
   Fill(g, yellow, x, y + h * 0.25f, w, h * 0.50f);
   // Escudo hacia el asta: corona, escudo cuartelado y columnas.
   float cx = x + w * 0.35f, cy = y + h * 0.50f;
   float sw = w * 0.16f, sh = h * 0.42f;
   float sx = cx - sw / 2, sy = cy - sh / 2;
   // columnas de Hercules
   Fill(g, Color.FromArgb(245, 240, 225), sx - sw * 0.34f, sy + sh * 0.18f, sw * 0.20f, sh * 0.72f);
   Fill(g, Color.FromArgb(245, 240, 225), sx + sw * 1.14f, sy + sh * 0.18f, sw * 0.20f, sh * 0.72f);
   Fill(g, yellow, sx - sw * 0.38f, sy + sh * 0.10f, sw * 0.28f, sh * 0.12f);
   Fill(g, yellow, sx + sw * 1.10f, sy + sh * 0.10f, sw * 0.28f, sh * 0.12f);
   // corona
   PointF[] crown = new PointF[] {
    new PointF(sx, sy - sh * 0.16f), new PointF(sx + sw * 0.18f, sy - sh * 0.34f),
    new PointF(sx + sw * 0.38f, sy - sh * 0.18f), new PointF(sx + sw * 0.50f, sy - sh * 0.38f),
    new PointF(sx + sw * 0.62f, sy - sh * 0.18f), new PointF(sx + sw * 0.82f, sy - sh * 0.34f),
    new PointF(sx + sw, sy - sh * 0.16f), new PointF(sx + sw, sy - sh * 0.04f),
    new PointF(sx, sy - sh * 0.04f) };
   using (SolidBrush b = new SolidBrush(yellow)) g.FillPolygon(b, crown);
   // escudo con punta inferior
   using (GraphicsPath shield = new GraphicsPath())
   {
    shield.AddLine(new PointF(sx, sy), new PointF(sx + sw, sy));
    shield.AddLine(new PointF(sx + sw, sy), new PointF(sx + sw, sy + sh * 0.68f));
    shield.AddCurve(new PointF[] {
     new PointF(sx + sw, sy + sh * 0.68f),
     new PointF(sx + sw * 0.78f, sy + sh * 0.94f),
     new PointF(cx, sy + sh),
     new PointF(sx + sw * 0.22f, sy + sh * 0.94f),
     new PointF(sx, sy + sh * 0.68f) });
    shield.CloseFigure();
    Region old = g.Clip;
    g.SetClip(shield);
    Fill(g, red, sx, sy, sw / 2, sh / 2);
    Fill(g, Color.FromArgb(245, 240, 225), sx + sw / 2, sy, sw / 2, sh / 2);
    Fill(g, Color.FromArgb(245, 240, 225), sx, sy + sh / 2, sw / 2, sh / 2);
    Fill(g, red, sx + sw / 2, sy + sh / 2, sw / 2, sh / 2);
    // castillo y leon insinuados, granada abajo
    Fill(g, yellow, sx + sw * 0.14f, sy + sh * 0.14f, sw * 0.22f, sh * 0.24f);
    Dot(g, Color.FromArgb(150, 30, 90), sx + sw * 0.75f, sy + sh * 0.26f, sw * 0.11f);
    Dot(g, yellow, sx + sw * 0.25f, sy + sh * 0.72f, sw * 0.10f);
    Dot(g, Color.FromArgb(150, 30, 90), cx, sy + sh * 0.88f, sw * 0.09f);
    g.Clip = old;
    using (Pen p = new Pen(Color.FromArgb(120, 85, 20), Math.Max(0.8f, h * 0.016f)))
     g.DrawPath(p, shield);
   }
  }

  void DrawUsa(Graphics g, float x, float y, float w, float h)
  {
   Color red = Color.FromArgb(179, 34, 52);
   Color blue = Color.FromArgb(36, 48, 110);
   // 13 franjas
   for (int i = 0; i < 13; i++)
    Fill(g, i % 2 == 0 ? red : Color.White,
     x, y + h * i / 13f, w, h / 13f + 1);
   // canton azul: 7 franjas de alto, 2/5 del ancho
   float cw = w * 0.40f, ch = h * 7f / 13f;
   Fill(g, blue, x, y, cw, ch);
   // 50 estrellas: 9 filas alternando 6 y 5
   float sr = Math.Max(0.9f, ch * 0.038f);
   for (int row = 0; row < 9; row++)
   {
    int cols = row % 2 == 0 ? 6 : 5;
    for (int col = 0; col < cols; col++)
    {
     float fx = cols == 6
      ? (col + 0.5f) / 6f
      : (col + 1f) / 6f;
     Star(g, Color.White, x + cw * fx,
      y + ch * (row + 0.5f) / 9f, sr, 0);
    }
   }
  }

  void DrawBrazil(Graphics g, float x, float y, float w, float h)
  {
   Color green = Color.FromArgb(0, 151, 57);
   Color yellow = Color.FromArgb(255, 223, 0);
   Color blue = Color.FromArgb(0, 39, 118);
   Fill(g, green, x, y, w, h);
   // rombo amarillo
   PointF[] diamond = new PointF[] {
    new PointF(x + w * 0.50f, y + h * 0.07f),
    new PointF(x + w * 0.93f, y + h * 0.50f),
    new PointF(x + w * 0.50f, y + h * 0.93f),
    new PointF(x + w * 0.07f, y + h * 0.50f) };
   using (SolidBrush b = new SolidBrush(yellow)) g.FillPolygon(b, diamond);
   // esfera azul
   float cx = x + w * 0.50f, cy = y + h * 0.50f, cr = h * 0.255f;
   Dot(g, blue, cx, cy, cr);
   Region old = g.Clip;
   using (GraphicsPath circle = new GraphicsPath())
   {
    circle.AddEllipse(cx - cr, cy - cr, cr * 2, cr * 2);
    g.SetClip(circle);
    // banda blanca curva descendente con el lema insinuado
    using (Pen p = new Pen(Color.White, Math.Max(1.6f, h * 0.052f)))
     g.DrawArc(p, cx - cr * 1.25f, cy - cr * 0.95f,
      cr * 2.5f, cr * 1.9f, 18, 128);
    using (Pen p = new Pen(green, Math.Max(0.8f, h * 0.020f)))
    {
     for (int i = 0; i < 7; i++)
     {
      float bx = cx - cr * 0.72f + i * cr * 0.24f;
      float by = cy + cr * 0.34f - (float)Math.Sin(i / 6.0 * Math.PI) * cr * 0.30f
       + (i - 3) * cr * 0.055f;
      g.DrawLine(p, bx, by - cr * 0.07f, bx + cr * 0.10f, by + cr * 0.07f);
     }
    }
    // Cruz del Sur y estrellitas bajo la banda
    float sr = Math.Max(0.9f, h * 0.022f);
    Star(g, Color.White, cx + cr * 0.10f, cy + cr * 0.34f, sr * 1.25f, 0);
    Star(g, Color.White, cx - cr * 0.10f, cy + cr * 0.58f, sr, 0);
    Star(g, Color.White, cx + cr * 0.30f, cy + cr * 0.60f, sr, 0);
    Star(g, Color.White, cx + cr * 0.08f, cy + cr * 0.80f, sr * 1.1f, 0);
    Star(g, Color.White, cx - cr * 0.48f, cy + cr * 0.42f, sr * 0.9f, 0);
    Star(g, Color.White, cx + cr * 0.58f, cy + cr * 0.34f, sr * 0.9f, 0);
    Star(g, Color.White, cx - cr * 0.62f, cy - cr * 0.38f, sr * 1.15f, 0);
    g.Clip = old;
   }
  }

  void DrawFrance(Graphics g, float x, float y, float w, float h)
  {
   Fill(g, Color.FromArgb(0, 85, 164), x, y, w / 3f + 1, h);
   Fill(g, Color.White, x + w / 3f, y, w / 3f + 1, h);
   Fill(g, Color.FromArgb(239, 65, 53), x + w * 2f / 3f, y, w / 3f + 1, h);
  }

  void DrawChina(Graphics g, float x, float y, float w, float h)
  {
   Fill(g, Color.FromArgb(222, 41, 16), x, y, w, h);
   Color gold = Color.FromArgb(255, 222, 0);
   float bx = x + w * 0.1667f, by = y + h * 0.25f;
   Star(g, gold, bx, by, h * 0.15f, 0);
   // cuatro estrellas menores en arco, una punta hacia la grande
   float[][] small = new float[][] {
    new float[] { 0.3333f, 0.10f },
    new float[] { 0.4167f, 0.20f },
    new float[] { 0.4167f, 0.35f },
    new float[] { 0.3333f, 0.45f } };
   foreach (float[] s in small)
   {
    float sx = x + w * s[0], sy = y + h * s[1];
    double ang = Math.Atan2(by - sy, bx - sx) * 180.0 / Math.PI;
    Star(g, gold, sx, sy, h * 0.05f, (float)(ang + 90));
   }
  }

  void DrawFlag(Graphics g, Rectangle r)
  {
   float x = r.X, y = r.Y, w = r.Width, h = r.Height;
   string code = LangCode == null ? "" : LangCode.ToLower();
   if (code == "es") DrawSpain(g, x, y, w, h);
   else if (code == "en") DrawUsa(g, x, y, w, h);
   else if (code == "pt") DrawBrazil(g, x, y, w, h);
   else if (code == "fr") DrawFrance(g, x, y, w, h);
   else if (code == "zh") DrawChina(g, x, y, w, h);
   else
   {
    Fill(g, Color.FromArgb(28, 26, 30), x, y, w, h);
    TextRenderer.DrawText(g, code.ToUpper(), Font, r,
     Color.FromArgb(226, 196, 116),
     TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
   }
  }

  protected override void OnPaint(PaintEventArgs e)
  {
   Graphics g = e.Graphics;
   g.SmoothingMode = SmoothingMode.AntiAlias;
   g.PixelOffsetMode = PixelOffsetMode.HighQuality;
   Rectangle r = FlagRect();
   int rad = Math.Max(3, Math.Min(9, r.Height / 7));
   using (GraphicsPath path = RoundPath(r, rad))
   {
    Region old = g.Clip;
    g.SetClip(path);
    DrawFlag(g, r);
    // brillo de cristal muy suave arriba, sin lavar los colores
    using (LinearGradientBrush gloss = new LinearGradientBrush(
     new Rectangle(r.X, r.Y, r.Width, Math.Max(4, r.Height / 2)),
     Color.FromArgb(26, 255, 246, 222), Color.FromArgb(0, 255, 246, 222),
     LinearGradientMode.Vertical))
     g.FillRectangle(gloss, r.X, r.Y, r.Width, Math.Max(4, r.Height / 2));
    g.Clip = old;
    Color border = selected || hover
     ? Color.FromArgb(226, 196, 116) : Color.FromArgb(84, 70, 42);
    using (Pen p = new Pen(border, selected ? 2.6f : hover ? 2f : 1.1f))
     g.DrawPath(p, path);
   }
  }
 }

 // Modal premium de resultado de instalacion: cristal oscuro, doble
 // filete dorado y emblema en doble anillo, acorde al resto de la app.
 // Sin MessageBox de Windows. DialogResult.Yes = ver Mods instalados.
 class InstallResultForm : Form
 {
  bool ok;
  string nameLabel, name, elapsed, nextStep, detail;
  int installedTotal;

  public InstallResultForm(bool ok, string nameLabel, string name,
   string elapsed, string nextStep, string detail, int installedTotal)
  {
   this.ok = ok;
   this.nameLabel = nameLabel;
   this.name = name == null || name.Length == 0 ? "-" : name;
   this.elapsed = elapsed == null || elapsed.Length == 0 ? "-" : elapsed;
   this.nextStep = nextStep == null ? "" : nextStep;
   this.detail = detail == null ? "" : detail;
   this.installedTotal = installedTotal;
   Text = I18n.T(ok ? "Instalado y verificado" : "No se instaló");
   ClientSize = new Size(660, ok ? 560 : 604);
   MinimumSize = ClientSize;
   MaximumSize = ClientSize;
   FormBorderStyle = FormBorderStyle.FixedDialog;
   MaximizeBox = false;
   MinimizeBox = false;
   ShowInTaskbar = false;
   StartPosition = FormStartPosition.CenterParent;
   BackColor = Color.FromArgb(10, 10, 12);
   ForeColor = Color.FromArgb(242, 238, 230);
   Font = new Font("Segoe UI", 11);
   DoubleBuffered = true;
   WindowChrome.Apply(this);

   int left = 44, width = ClientSize.Width - 88;
   Label eyebrow = MakeLabel(
    I18n.T(ok ? "I N S T A L A C I Ó N   C O M P L E T A"
     : "R E V I S Á   E L   D E T A L L E"),
    left, 118, width, 24, Color.FromArgb(201, 162, 75), 9, true);
   eyebrow.TextAlign = ContentAlignment.MiddleCenter;

   Label title = MakeLabel(
    I18n.T(ok ? "Instalado y verificado" : "No se instaló"),
    left, 144, width, 48, Color.FromArgb(246, 242, 233), 27, false);
   try { title.Font = new Font("Segoe UI Light", 27); } catch { }
   title.TextAlign = ContentAlignment.MiddleCenter;

   Label sub = MakeLabel(ok
    ? I18n.T("Ya aparece en Mods instalados") +
      (installedTotal > 0 ? " (" + installedTotal + ")." : ".")
    : I18n.T("No se instaló"),
    left, 194, width, 26, Color.FromArgb(165, 158, 144), 11, false);
   sub.TextAlign = ContentAlignment.MiddleCenter;

   int y = 238;
   y = AddInfoRow(y, I18n.T(nameLabel), this.name, true);
   y = AddInfoRow(y, I18n.T("Tiempo de instalación"), this.elapsed, false);
   if (ok)
    y = AddInfoRow(y, I18n.T("Próximo paso"), I18n.T(this.nextStep), false);
   else
    y = AddInfoRow(y, I18n.T("Detalle"), I18n.T(this.detail), false);

   int btnY = ClientSize.Height - 78;
   if (ok)
   {
    Button view = MakeButton(I18n.T("Ver mods instalados"),
     left, btnY, 270, false);
    view.Click += delegate(object s, EventArgs e)
    { DialogResult = DialogResult.Yes; Close(); };
    Button done = MakeButton(I18n.T("Listo"),
     ClientSize.Width - left - 220, btnY, 220, true);
    done.Click += delegate(object s, EventArgs e)
    { DialogResult = DialogResult.OK; Close(); };
    AcceptButton = done;
    CancelButton = done;
   }
   else
   {
    Button done = MakeButton(I18n.T("Listo"),
     (ClientSize.Width - 240) / 2, btnY, 240, true);
    done.Click += delegate(object s, EventArgs e)
    { DialogResult = DialogResult.OK; Close(); };
    AcceptButton = done;
    CancelButton = done;
   }
  }

  Label MakeLabel(string text, int x, int y, int w, int h,
   Color color, float size, bool bold)
  {
   Label l = new Label();
   l.Text = text;
   l.Left = x; l.Top = y; l.Width = w; l.Height = h;
   l.ForeColor = color;
   l.Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular);
   l.BackColor = Color.Transparent;
   l.AccessibleDescription = "__notranslate__";
   Controls.Add(l);
   return l;
  }

  int AddInfoRow(int y, string label, string value, bool mono)
  {
   int left = 44, width = ClientSize.Width - 88;
   bool tall = value != null && value.Length > 72;
   int h = tall ? 86 : 58;
   Panel card = new Panel();
   card.Left = left; card.Top = y; card.Width = width; card.Height = h;
   card.BackColor = Color.Transparent;
   card.AccessibleDescription = "__notranslate__";
   card.Paint += delegate(object s, PaintEventArgs e)
   {
    Graphics g = e.Graphics;
    g.SmoothingMode = SmoothingMode.AntiAlias;
    Rectangle r = new Rectangle(1, 1, card.Width - 3, card.Height - 3);
    using (GraphicsPath path = RoundedPanel.Round(r, 14))
    {
     using (LinearGradientBrush b = new LinearGradientBrush(r,
      Color.FromArgb(30, 28, 32), Color.FromArgb(17, 16, 20),
      LinearGradientMode.Vertical))
      g.FillPath(b, path);
     using (Pen p = new Pen(Color.FromArgb(96, 78, 40), 1.1f))
      g.DrawPath(p, path);
     using (Pen hi = new Pen(Color.FromArgb(52, 255, 238, 190), 1f))
      g.DrawArc(hi, r.X + 1, r.Y + 1, 26, 26, 180, 90);
    }
   };
   Controls.Add(card);
   Label lab = MakeLabel(label.ToUpper(), 22, 10,
    width - 44, 20, Color.FromArgb(201, 162, 75), 8.5f, true);
   card.Controls.Add(lab);
   lab.BringToFront();
   Label val = MakeLabel(value, 22, 30,
    width - 44, h - 36,
    mono ? Color.FromArgb(226, 196, 116) : Color.FromArgb(242, 238, 230),
    mono ? 15 : 11.5f, mono);
   if (mono)
   {
    try { val.Font = new Font("Consolas", 15, FontStyle.Bold); } catch { }
   }
   card.Controls.Add(val);
   val.BringToFront();
   return y + h + 12;
  }

  Button MakeButton(string text, int x, int y, int w, bool primary)
  {
   Button b = new Button();
   b.Text = text;
   b.Left = x; b.Top = y; b.Width = w; b.Height = 48;
   b.BackColor = primary
    ? Color.FromArgb(216, 184, 102) : Color.FromArgb(28, 26, 30);
   b.ForeColor = primary
    ? Color.FromArgb(26, 19, 7) : Color.FromArgb(226, 196, 116);
   b.Font = new Font("Segoe UI", 12, FontStyle.Bold);
   b.FlatStyle = FlatStyle.Flat;
   b.FlatAppearance.BorderColor = Color.FromArgb(122, 96, 42);
   b.FlatAppearance.BorderSize = 1;
   b.Cursor = Cursors.Hand;
   b.AccessibleDescription = "__notranslate__";
   Controls.Add(b);
   return b;
  }

  protected override void OnPaintBackground(PaintEventArgs e)
  {
   Graphics g = e.Graphics;
   g.SmoothingMode = SmoothingMode.AntiAlias;
   Rectangle r = ClientRectangle;
   using (LinearGradientBrush b = new LinearGradientBrush(r,
    Color.FromArgb(18, 16, 20), Color.FromArgb(8, 8, 10),
    LinearGradientMode.Vertical))
    g.FillRectangle(b, r);
   // resplandor calido detras del emblema
   using (GraphicsPath glow = new GraphicsPath())
   {
    glow.AddEllipse(r.Width / 2 - 190, -70, 380, 260);
    using (PathGradientBrush pg = new PathGradientBrush(glow))
    {
     pg.CenterColor = Color.FromArgb(72, 216, 184, 102);
     pg.SurroundColors = new Color[] { Color.FromArgb(0, 216, 184, 102) };
     g.FillPath(pg, glow);
    }
   }
   // doble filete dorado tipo joyeria
   using (GraphicsPath outer = RoundedPanel.Round(
    new Rectangle(10, 10, r.Width - 21, r.Height - 21), 18))
   using (Pen p = new Pen(Color.FromArgb(122, 96, 42), 1.2f))
    g.DrawPath(p, outer);
   using (GraphicsPath inner = RoundedPanel.Round(
    new Rectangle(16, 16, r.Width - 33, r.Height - 33), 15))
   using (Pen p = new Pen(Color.FromArgb(52, 201, 162, 75), 1f))
    g.DrawPath(p, inner);
   // emblema: doble anillo con tilde dorada (o aviso si fallo)
   int cx = r.Width / 2, cy = 70;
   using (Pen p = new Pen(Color.FromArgb(201, 162, 75), 2f))
    g.DrawEllipse(p, cx - 34, cy - 34, 68, 68);
   using (Pen p = new Pen(Color.FromArgb(96, 78, 40), 1.2f))
    g.DrawEllipse(p, cx - 27, cy - 27, 54, 54);
   if (ok)
   {
    using (Pen p = new Pen(Color.FromArgb(226, 196, 116), 5f))
    {
     p.StartCap = LineCap.Round;
     p.EndCap = LineCap.Round;
     p.LineJoin = LineJoin.Round;
     g.DrawLines(p, new PointF[] {
      new PointF(cx - 15, cy + 1),
      new PointF(cx - 5, cy + 12),
      new PointF(cx + 16, cy - 13) });
    }
   }
   else
   {
    using (Pen p = new Pen(Color.FromArgb(230, 140, 130), 5f))
    {
     p.StartCap = LineCap.Round;
     p.EndCap = LineCap.Round;
     g.DrawLine(p, cx, cy - 14, cx, cy + 6);
    }
    using (SolidBrush b = new SolidBrush(Color.FromArgb(230, 140, 130)))
     g.FillEllipse(b, cx - 3, cy + 12, 6, 6);
   }
  }
 }

 
// Confirmacion premium antes de reinstalar un modelo ya instalado.
// DialogResult.OK = reinstalar; Cancel = no tocar nada.
class ReinstallConfirmForm : Form
{
 string model, installedName, detail;
 bool replace;

 public ReinstallConfirmForm(string model, string installedName,
  string detail, bool replace)
 {
  this.model = model == null || model.Length == 0 ? "-" : model;
  this.installedName = installedName == null || installedName.Length == 0
   ? "-" : installedName;
  this.detail = detail == null || detail.Length == 0 ? "Activo" : detail;
  this.replace = replace;
  Text = I18n.T("Ya est\u00e1 instalado");
  ClientSize = new Size(660, 640);
  MinimumSize = ClientSize;
  MaximumSize = ClientSize;
  FormBorderStyle = FormBorderStyle.FixedDialog;
  MaximizeBox = false;
  MinimizeBox = false;
  ShowInTaskbar = false;
  StartPosition = FormStartPosition.CenterParent;
  BackColor = Color.FromArgb(10, 10, 12);
  ForeColor = Color.FromArgb(242, 238, 230);
  Font = new Font("Segoe UI", 11);
  DoubleBuffered = true;
  WindowChrome.Apply(this);

  int left = 44, width = ClientSize.Width - 88;
  Label eyebrow = MakeLabel(I18n.T("M O D   Y A   I N S T A L A D O"),
   left, 118, width, 24, Color.FromArgb(201, 162, 75), 9, true);
  eyebrow.TextAlign = ContentAlignment.MiddleCenter;

  Label title = MakeLabel(I18n.T("Ya est\u00e1 instalado"),
   left, 144, width, 48, Color.FromArgb(246, 242, 233), 27, false);
  try { title.Font = new Font("Segoe UI Light", 27); } catch { }
  title.TextAlign = ContentAlignment.MiddleCenter;

  Label sub = MakeLabel(I18n.T(
   "Este modelo ya est\u00e1 en tu runner. Si reinstal\u00e1s, se reemplaza esa instalaci\u00f3n; no se tocan tus otros mods."),
   left, 194, width, 44, Color.FromArgb(165, 158, 144), 11, false);
  sub.TextAlign = ContentAlignment.MiddleCenter;

  int y = 252;
  y = AddInfoRow(y, I18n.T("Modelo"), this.model, false);
  y = AddInfoRow(y,
   I18n.T(replace ? "Auto reemplazado" : "Nombre en el trainer"),
   this.installedName, true);
  y = AddInfoRow(y, I18n.T("Estado actual"), I18n.T(this.detail), false);

  int btnY = ClientSize.Height - 78;
  Button cancel = MakeButton(I18n.T("Cancelar"), left, btnY, 240, false);
  cancel.Click += delegate(object s, EventArgs e)
  { DialogResult = DialogResult.Cancel; Close(); };
  Button reinstall = MakeButton(I18n.T("Reinstalar"),
   ClientSize.Width - left - 260, btnY, 260, true);
  reinstall.Click += delegate(object s, EventArgs e)
  { DialogResult = DialogResult.OK; Close(); };
  AcceptButton = reinstall;
  CancelButton = cancel;
 }

 Label MakeLabel(string text, int x, int y, int w, int h,
  Color color, float size, bool bold)
 {
  Label l = new Label();
  l.Text = text;
  l.Left = x; l.Top = y; l.Width = w; l.Height = h;
  l.ForeColor = color;
  l.Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular);
  l.BackColor = Color.Transparent;
  l.AccessibleDescription = "__notranslate__";
  Controls.Add(l);
  return l;
 }

 int AddInfoRow(int y, string label, string value, bool mono)
 {
  int left = 44, width = ClientSize.Width - 88;
  int h = 58;
  Panel card = new Panel();
  card.Left = left; card.Top = y; card.Width = width; card.Height = h;
  card.BackColor = Color.Transparent;
  card.AccessibleDescription = "__notranslate__";
  card.Paint += delegate(object s, PaintEventArgs e)
  {
   Graphics g = e.Graphics;
   g.SmoothingMode = SmoothingMode.AntiAlias;
   Rectangle r = new Rectangle(1, 1, card.Width - 3, card.Height - 3);
   using (GraphicsPath path = RoundedPanel.Round(r, 14))
   {
    using (LinearGradientBrush b = new LinearGradientBrush(r,
     Color.FromArgb(30, 28, 32), Color.FromArgb(17, 16, 20),
     LinearGradientMode.Vertical))
     g.FillPath(b, path);
    using (Pen pen = new Pen(Color.FromArgb(96, 78, 40), 1.1f))
     g.DrawPath(pen, path);
   }
  };
  Controls.Add(card);
  Label lab = MakeLabel(label.ToUpper(), 22, 10,
   width - 44, 20, Color.FromArgb(201, 162, 75), 8.5f, true);
  card.Controls.Add(lab);
  lab.BringToFront();
  Label val = MakeLabel(value, 22, 30, width - 44, h - 36,
   mono ? Color.FromArgb(226, 196, 116) : Color.FromArgb(242, 238, 230),
   mono ? 15 : 11.5f, mono);
  if (mono)
  {
   try { val.Font = new Font("Consolas", 15, FontStyle.Bold); } catch { }
  }
  card.Controls.Add(val);
  val.BringToFront();
  return y + h + 12;
 }

 Button MakeButton(string text, int x, int y, int w, bool primary)
 {
  Button b = new Button();
  b.Text = text;
  b.Left = x; b.Top = y; b.Width = w; b.Height = 48;
  b.BackColor = primary
   ? Color.FromArgb(216, 184, 102) : Color.FromArgb(28, 26, 30);
  b.ForeColor = primary
   ? Color.FromArgb(26, 19, 7) : Color.FromArgb(226, 196, 116);
  b.Font = new Font("Segoe UI", 12, FontStyle.Bold);
  b.FlatStyle = FlatStyle.Flat;
  b.FlatAppearance.BorderColor = Color.FromArgb(122, 96, 42);
  b.FlatAppearance.BorderSize = 1;
  b.Cursor = Cursors.Hand;
  b.AccessibleDescription = "__notranslate__";
  Controls.Add(b);
  return b;
 }

 protected override void OnPaintBackground(PaintEventArgs e)
 {
  Graphics g = e.Graphics;
  g.SmoothingMode = SmoothingMode.AntiAlias;
  Rectangle r = ClientRectangle;
  using (LinearGradientBrush b = new LinearGradientBrush(r,
   Color.FromArgb(18, 16, 20), Color.FromArgb(8, 8, 10),
   LinearGradientMode.Vertical))
   g.FillRectangle(b, r);
  using (GraphicsPath glow = new GraphicsPath())
  {
   glow.AddEllipse(r.Width / 2 - 190, -70, 380, 260);
   using (PathGradientBrush pg = new PathGradientBrush(glow))
   {
    pg.CenterColor = Color.FromArgb(72, 216, 184, 102);
    pg.SurroundColors = new Color[] { Color.FromArgb(0, 216, 184, 102) };
    g.FillPath(pg, glow);
   }
  }
  using (GraphicsPath outer = RoundedPanel.Round(
   new Rectangle(10, 10, r.Width - 21, r.Height - 21), 18))
  using (Pen pen = new Pen(Color.FromArgb(122, 96, 42), 1.2f))
   g.DrawPath(pen, outer);
  using (GraphicsPath inner = RoundedPanel.Round(
   new Rectangle(16, 16, r.Width - 33, r.Height - 33), 15))
  using (Pen pen = new Pen(Color.FromArgb(52, 201, 162, 75), 1f))
   g.DrawPath(pen, inner);
  int cx = r.Width / 2, cy = 70;
  using (Pen pen = new Pen(Color.FromArgb(201, 162, 75), 2f))
   g.DrawEllipse(pen, cx - 34, cy - 34, 68, 68);
  using (Pen pen = new Pen(Color.FromArgb(96, 78, 40), 1.2f))
   g.DrawEllipse(pen, cx - 27, cy - 27, 54, 54);
  using (Pen pen = new Pen(Color.FromArgb(226, 196, 116), 5f))
  {
   pen.StartCap = LineCap.Round;
   pen.EndCap = LineCap.Round;
   pen.LineJoin = LineJoin.Round;
   g.DrawArc(pen, cx - 15, cy - 15, 30, 30, 35, 290);
   g.DrawLines(pen, new PointF[] {
    new PointF(cx + 16, cy - 16),
    new PointF(cx + 17, cy - 4),
    new PointF(cx + 5, cy - 6) });
  }
 }
}

// Confirmacion premium antes de borrar un mod instalado.
// DialogResult.OK = borrar; Cancel = no tocar nada. Cancelar es el defecto.
class DeleteConfirmForm : Form
{
 string model, installedName, detail;
 public DeleteConfirmForm(string model, string installedName, string detail)
 {
  this.model = model == null || model.Length == 0 ? "-" : model;
  this.installedName = installedName == null || installedName.Length == 0 ? "-" : installedName;
  this.detail = detail == null ? "" : detail;
  Text = I18n.T("Borrar mod");
  ClientSize = new Size(660, 640);
  MinimumSize = ClientSize; MaximumSize = ClientSize;
  FormBorderStyle = FormBorderStyle.FixedDialog;
  MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false;
  StartPosition = FormStartPosition.CenterParent;
  BackColor = Color.FromArgb(10, 10, 12);
  ForeColor = Color.FromArgb(242, 238, 230);
  Font = new Font("Segoe UI", 11); DoubleBuffered = true;
  WindowChrome.Apply(this);
  int left = 44, width = ClientSize.Width - 88;
  Label eyebrow = MakeLabel(I18n.T("M O D S   I N S T A L A D O S"), left, 118, width, 24, Color.FromArgb(201, 162, 75), 9, true);
  eyebrow.TextAlign = ContentAlignment.MiddleCenter;
  Label title = MakeLabel(I18n.T("¿Borrar este mod?"), left, 144, width, 48, Color.FromArgb(246, 242, 233), 27, false);
  try { title.Font = new Font("Segoe UI Light", 27); } catch { }
  title.TextAlign = ContentAlignment.MiddleCenter;
  Label sub = MakeLabel(this.detail, left, 194, width, 58, Color.FromArgb(165, 158, 144), 11, false);
  sub.TextAlign = ContentAlignment.MiddleCenter;
  int y = 266;
  y = AddInfoRow(y, I18n.T("Modelo"), this.model, false);
  y = AddInfoRow(y, I18n.T("Nombre instalado"), this.installedName, true);
  int btnY = ClientSize.Height - 78;
  Button cancel = MakeButton(I18n.T("Cancelar"), left, btnY, 240, false);
  cancel.Click += delegate(object s, EventArgs e) { DialogResult = DialogResult.Cancel; Close(); };
  Button del = MakeButton(I18n.T("Borrar"), ClientSize.Width - left - 260, btnY, 260, true);
  del.Click += delegate(object s, EventArgs e) { DialogResult = DialogResult.OK; Close(); };
  AcceptButton = cancel; CancelButton = cancel;
 }
 Label MakeLabel(string text, int x, int y, int w, int h, Color color, float size, bool bold)
 {
  Label l = new Label(); l.Text = text; l.Left = x; l.Top = y; l.Width = w; l.Height = h;
  l.ForeColor = color; l.Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular);
  l.BackColor = Color.Transparent; l.AccessibleDescription = "__notranslate__"; Controls.Add(l); return l;
 }
 int AddInfoRow(int y, string label, string value, bool mono)
 {
  int left = 44, width = ClientSize.Width - 88, h = 58;
  Panel card = new Panel(); card.Left = left; card.Top = y; card.Width = width; card.Height = h;
  card.BackColor = Color.Transparent; card.AccessibleDescription = "__notranslate__";
  card.Paint += delegate(object s, PaintEventArgs e)
  {
   Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
   Rectangle r = new Rectangle(1, 1, card.Width - 3, card.Height - 3);
   using (GraphicsPath path = RoundedPanel.Round(r, 14))
   {
    using (LinearGradientBrush b = new LinearGradientBrush(r, Color.FromArgb(30, 28, 32), Color.FromArgb(17, 16, 20), LinearGradientMode.Vertical)) g.FillPath(b, path);
    using (Pen pen = new Pen(Color.FromArgb(96, 78, 40), 1.1f)) g.DrawPath(pen, path);
   }
  };
  Controls.Add(card);
  Label lab = MakeLabel(label.ToUpper(), 22, 10, width - 44, 20, Color.FromArgb(201, 162, 75), 8.5f, true);
  card.Controls.Add(lab); lab.BringToFront();
  Label val = MakeLabel(value, 22, 30, width - 44, h - 36, mono ? Color.FromArgb(226, 196, 116) : Color.FromArgb(242, 238, 230), mono ? 15 : 11.5f, mono);
  if (mono) { try { val.Font = new Font("Consolas", 15, FontStyle.Bold); } catch { } }
  card.Controls.Add(val); val.BringToFront();
  return y + h + 12;
 }
 Button MakeButton(string text, int x, int y, int w, bool danger)
 {
  Button b = new Button(); b.Text = text; b.Left = x; b.Top = y; b.Width = w; b.Height = 48;
  b.BackColor = danger ? Color.FromArgb(122, 42, 36) : Color.FromArgb(28, 26, 30);
  b.ForeColor = danger ? Color.FromArgb(255, 226, 218) : Color.FromArgb(226, 196, 116);
  b.Font = new Font("Segoe UI", 12, FontStyle.Bold); b.FlatStyle = FlatStyle.Flat;
  b.FlatAppearance.BorderColor = danger ? Color.FromArgb(190, 90, 78) : Color.FromArgb(122, 96, 42);
  b.FlatAppearance.BorderSize = 1; b.Cursor = Cursors.Hand; b.AccessibleDescription = "__notranslate__";
  Controls.Add(b); return b;
 }
 protected override void OnPaintBackground(PaintEventArgs e)
 {
  Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
  Rectangle r = ClientRectangle;
  using (LinearGradientBrush b = new LinearGradientBrush(r, Color.FromArgb(18, 16, 20), Color.FromArgb(8, 8, 10), LinearGradientMode.Vertical)) g.FillRectangle(b, r);
  using (GraphicsPath outer = RoundedPanel.Round(new Rectangle(10, 10, r.Width - 21, r.Height - 21), 18))
  using (Pen pen = new Pen(Color.FromArgb(122, 96, 42), 1.2f)) g.DrawPath(pen, outer);
  int cx = r.Width / 2, cy = 70;
  using (Pen pen = new Pen(Color.FromArgb(201, 162, 75), 2f)) g.DrawEllipse(pen, cx - 34, cy - 34, 68, 68);
  using (Pen pen = new Pen(Color.FromArgb(230, 140, 130), 5f))
  {
   pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
   g.DrawLine(pen, cx - 14, cy - 14, cx + 14, cy + 14);
   g.DrawLine(pen, cx + 14, cy - 14, cx - 14, cy + 14);
  }
 }
}

// Cambiar el nombre visible de un mod instalado (solo biblioteca; el
// nombre interno/trainer no se toca, asi no se rompe nada en el juego).
class RenameModForm : Form
{
 TextBox box;
 public string NewName { get { return box.Text; } }
 public RenameModForm(string current, string internalName)
 {
  Text = I18n.T("Cambiar nombre");
  ClientSize = new Size(560, 360);
  MinimumSize = ClientSize; MaximumSize = ClientSize;
  FormBorderStyle = FormBorderStyle.FixedDialog;
  MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false;
  StartPosition = FormStartPosition.CenterParent;
  BackColor = Color.FromArgb(10, 10, 12);
  ForeColor = Color.FromArgb(242, 238, 230);
  Font = new Font("Segoe UI", 11); DoubleBuffered = true;
  WindowChrome.Apply(this);
  int left = 40, width = ClientSize.Width - 80;
  Label eyebrow = MakeLabel(I18n.T("M O D S   I N S T A L A D O S"), left, 36, width, 24, Color.FromArgb(201, 162, 75), 9, true);
  eyebrow.TextAlign = ContentAlignment.MiddleCenter;
  Label title = MakeLabel(I18n.T("Cambiar nombre"), left, 62, width, 44, Color.FromArgb(246, 242, 233), 24, false);
  try { title.Font = new Font("Segoe UI Light", 24); } catch { }
  title.TextAlign = ContentAlignment.MiddleCenter;
  box = new TextBox();
  box.Left = left; box.Top = 128; box.Width = width; box.Height = 40;
  box.BackColor = Color.FromArgb(20, 19, 23);
  box.ForeColor = Color.FromArgb(242, 238, 230);
  box.BorderStyle = BorderStyle.FixedSingle;
  box.Font = new Font("Segoe UI", 14, FontStyle.Bold);
  box.Text = current == null ? "" : current;
  box.AccessibleDescription = "__notranslate__";
  Controls.Add(box);
  Label note = MakeLabel(I18n.T("Solo cambia cómo se ve en tu biblioteca. El nombre en el trainer queda igual."), left, 182, width, 52, Color.FromArgb(165, 158, 144), 10.5f, false);
  note.TextAlign = ContentAlignment.TopCenter;
  if (internalName != null && internalName.Length > 0)
  {
   Label intern = MakeLabel(internalName, left, 232, width, 24, Color.FromArgb(226, 196, 116), 11, true);
   try { intern.Font = new Font("Consolas", 11, FontStyle.Bold); } catch { }
   intern.TextAlign = ContentAlignment.MiddleCenter;
  }
  int btnY = ClientSize.Height - 72;
  Button cancel = MakeButton(I18n.T("Cancelar"), left, btnY, 220, false);
  cancel.Click += delegate(object s, EventArgs e) { DialogResult = DialogResult.Cancel; Close(); };
  Button save = MakeButton(I18n.T("Guardar"), ClientSize.Width - left - 220, btnY, 220, true);
  save.Click += delegate(object s, EventArgs e)
  {
   if (box.Text.Trim().Length == 0) { box.Focus(); return; }
   DialogResult = DialogResult.OK; Close();
  };
  AcceptButton = save; CancelButton = cancel;
  Shown += delegate(object s, EventArgs e) { box.Focus(); box.SelectAll(); };
 }
 Label MakeLabel(string text, int x, int y, int w, int h, Color color, float size, bool bold)
 {
  Label l = new Label(); l.Text = text; l.Left = x; l.Top = y; l.Width = w; l.Height = h;
  l.ForeColor = color; l.Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular);
  l.BackColor = Color.Transparent; l.AccessibleDescription = "__notranslate__"; Controls.Add(l); return l;
 }
 Button MakeButton(string text, int x, int y, int w, bool primary)
 {
  Button b = new Button(); b.Text = text; b.Left = x; b.Top = y; b.Width = w; b.Height = 48;
  b.BackColor = primary ? Color.FromArgb(58, 48, 26) : Color.FromArgb(28, 26, 30);
  b.ForeColor = Color.FromArgb(226, 196, 116);
  b.Font = new Font("Segoe UI", 12, FontStyle.Bold); b.FlatStyle = FlatStyle.Flat;
  b.FlatAppearance.BorderColor = Color.FromArgb(122, 96, 42);
  b.FlatAppearance.BorderSize = 1; b.Cursor = Cursors.Hand; b.AccessibleDescription = "__notranslate__";
  Controls.Add(b); return b;
 }
 protected override void OnPaintBackground(PaintEventArgs e)
 {
  Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
  Rectangle r = ClientRectangle;
  using (LinearGradientBrush b = new LinearGradientBrush(r, Color.FromArgb(18, 16, 20), Color.FromArgb(8, 8, 10), LinearGradientMode.Vertical)) g.FillRectangle(b, r);
  using (GraphicsPath outer = RoundedPanel.Round(new Rectangle(10, 10, r.Width - 21, r.Height - 21), 18))
  using (Pen pen = new Pen(Color.FromArgb(122, 96, 42), 1.2f)) g.DrawPath(pen, outer);
 }
}

// Confirmar el punto (x,y,z) de un mapa addon GTA V.
 class MapPointForm : Form
 {
  TextBox box;
  Label errorLabel;
  public string PointText { get; private set; }

  public MapPointForm(string initialPoint)
  {
   string initial = initialPoint == null || initialPoint.Trim().Length == 0
    ? "0,0,50" : initialPoint.Trim();
   string normalized;
   PointText = TryParsePoint(initial, out normalized) ? normalized : initial;
   Text = I18n.T("Punto del mapa addon");
   ClientSize = new Size(580, 340);
   MinimumSize = new Size(580, 340);
   FormBorderStyle = FormBorderStyle.FixedDialog;
   MaximizeBox = false;
   MinimizeBox = false;
   StartPosition = FormStartPosition.CenterParent;
   BackColor = Color.FromArgb(10, 10, 12);
   ForeColor = Color.FromArgb(242, 238, 230);
   Font = new Font("Segoe UI", 11);
   DoubleBuffered = true;
   WindowChrome.Apply(this);

   Label eyebrow = new Label();
   eyebrow.Text = "M A P A   A D D O N";
   eyebrow.Left = 32; eyebrow.Top = 24; eyebrow.Width = 400; eyebrow.Height = 22;
   eyebrow.ForeColor = Color.FromArgb(201, 162, 75);
   eyebrow.Font = new Font("Segoe UI", 9, FontStyle.Bold);
   eyebrow.BackColor = Color.Transparent;
   Controls.Add(eyebrow);

   Label title = new Label();
   title.Text = I18n.T("Punto del mapa addon");
   title.Left = 30; title.Top = 48; title.Width = 520; title.Height = 42;
   title.ForeColor = Color.FromArgb(246, 242, 233);
   title.BackColor = Color.Transparent;
   try { title.Font = new Font("Segoe UI Light", 22); }
   catch { title.Font = new Font("Segoe UI", 22); }
   Controls.Add(title);

   Label body = new Label();
   body.Text = I18n.T("Confirmá dónde va el lugar nuevo en GTA VI (x,y,z). El punto inicial es solo un punto de partida: si queda flotando o enterrado, reinstalalo con otro punto.");
   body.Left = 32; body.Top = 100; body.Width = 516; body.Height = 62;
   body.ForeColor = Color.FromArgb(165, 158, 144);
   body.Font = new Font("Segoe UI", 10.5f);
   body.BackColor = Color.Transparent;
   Controls.Add(body);

   box = new TextBox();
   box.Text = initial;
   box.Left = 32; box.Top = 176; box.Width = 516; box.Height = 38;
   box.BackColor = Color.FromArgb(20, 19, 23);
   box.ForeColor = Color.FromArgb(242, 238, 230);
   box.BorderStyle = BorderStyle.FixedSingle;
   box.Font = new Font("Segoe UI", 14, FontStyle.Bold);
   box.TextAlign = HorizontalAlignment.Center;
   box.AccessibleDescription = "__notranslate__";
   Controls.Add(box);

   errorLabel = new Label();
   errorLabel.Text = "";
   errorLabel.Left = 32; errorLabel.Top = 224; errorLabel.Width = 516;
   errorLabel.Height = 26;
   errorLabel.ForeColor = Color.FromArgb(230, 140, 130);
   errorLabel.Font = new Font("Segoe UI", 10.5f);
   errorLabel.BackColor = Color.Transparent;
   errorLabel.TextAlign = ContentAlignment.MiddleCenter;
   Controls.Add(errorLabel);

   Button ok = MakeButton(I18n.T("Usar este punto"), 148, 268, 200, true);
   Button cancel = MakeButton(I18n.T("Cancelar"), 364, 268, 184, false);
   cancel.DialogResult = DialogResult.Cancel;
   ok.Click += delegate(object s, EventArgs e) { Confirm(); };
   AcceptButton = ok;
   CancelButton = cancel;
   I18n.Apply(this);
   box.SelectAll();
  }

  Button MakeButton(string text, int x, int y, int w, bool primary)
  {
   Button b = new Button();
   b.Text = text;
   b.Left = x; b.Top = y; b.Width = w; b.Height = 46;
   b.BackColor = primary ? Color.FromArgb(216, 184, 102) : Color.FromArgb(28, 26, 30);
   b.ForeColor = primary ? Color.FromArgb(26, 19, 7) : Color.FromArgb(226, 196, 116);
   b.Font = new Font("Segoe UI", 12, FontStyle.Bold);
   b.FlatStyle = FlatStyle.Flat;
   b.FlatAppearance.BorderColor = Color.FromArgb(122, 96, 42);
   b.FlatAppearance.BorderSize = 1;
   b.Cursor = Cursors.Hand;
   Controls.Add(b);
   return b;
  }

  void Confirm()
  {
   string normalized;
   if (TryParsePoint(box.Text, out normalized))
   {
    PointText = normalized;
    DialogResult = DialogResult.OK;
    Close();
   }
   else
   {
    errorLabel.Text = I18n.T("Punto inválido: usá el formato x,y,z (ejemplo 0,0,50).");
    box.Focus();
    box.SelectAll();
   }
  }

  // Formato interno con punto decimal y comas como separador: x,y,z.
  // Tambien acepta separador ";" o espacios, y ahi la coma decimal vale.
  static bool TryParsePoint(string s, out string normalized)
  {
   normalized = null;
   if (s == null) return false;
   s = s.Trim();
   if (s.Length == 0) return false;
   string[] parts;
   if (s.IndexOf(';') >= 0)
   {
    parts = s.Split(';');
    for (int i = 0; i < parts.Length; i++)
     parts[i] = parts[i].Trim().Replace(',', '.');
   }
   else if (s.IndexOf(',') >= 0)
   {
    parts = s.Split(',');
    for (int i = 0; i < parts.Length; i++) parts[i] = parts[i].Trim();
   }
   else
   {
    parts = s.Split(new char[] { ' ', '\t' },
     StringSplitOptions.RemoveEmptyEntries);
   }
   if (parts.Length != 3) return false;
   for (int i = 0; i < 3; i++)
   {
    if (!Regex.IsMatch(parts[i],
     @"^[+-]?(\d+(\.\d*)?|\.\d+)([eE][+-]?\d+)?$")) return false;
    double v;
    if (!double.TryParse(parts[i], NumberStyles.Float,
     CultureInfo.InvariantCulture, out v)) return false;
    if (double.IsNaN(v) || double.IsInfinity(v)) return false;
    if (parts[i].StartsWith("+")) parts[i] = parts[i].Substring(1);
   }
   normalized = parts[0] + "," + parts[1] + "," + parts[2];
   return true;
  }
 }

 // Elegir la carpeta principal del runner (la que contiene mods).
 // Detecta candidatos en Descargas/Escritorio/Documentos y deja buscar a mano.
 class RunnerPickerForm : Form
 {
  ListBox list;
  TextBox manual;
  Label statusLabel;
  Button okBtn;
  List<string> candRoots = new List<string>();
  List<string> candMods = new List<string>();
  List<string> candNames = new List<string>();
  List<string> candDetails = new List<string>();
  bool syncing = false;
  public string ChosenModsDir { get; private set; }

  public RunnerPickerForm()
  {
   ChosenModsDir = null;
   Text = I18n.T("Elegí la carpeta del runner");
   ClientSize = new Size(780, 660);
   MinimumSize = new Size(780, 660);
   FormBorderStyle = FormBorderStyle.FixedDialog;
   MaximizeBox = false;
   MinimizeBox = false;
   StartPosition = FormStartPosition.CenterParent;
   BackColor = Color.FromArgb(10, 10, 12);
   ForeColor = Color.FromArgb(242, 238, 230);
   Font = new Font("Segoe UI", 11);
   DoubleBuffered = true;
   WindowChrome.Apply(this);

   Label eyebrow = new Label();
   eyebrow.Text = "R U N N E R";
   eyebrow.Left = 32; eyebrow.Top = 24; eyebrow.Width = 400; eyebrow.Height = 22;
   eyebrow.ForeColor = Color.FromArgb(201, 162, 75);
   eyebrow.Font = new Font("Segoe UI", 9, FontStyle.Bold);
   eyebrow.BackColor = Color.Transparent;
   Controls.Add(eyebrow);

   Label title = new Label();
   title.Text = I18n.T("Elegí la carpeta del runner");
   title.Left = 30; title.Top = 48; title.Width = 700; title.Height = 42;
   title.ForeColor = Color.FromArgb(246, 242, 233);
   title.BackColor = Color.Transparent;
   try { title.Font = new Font("Segoe UI Light", 22); }
   catch { title.Font = new Font("Segoe UI", 22); }
   Controls.Add(title);

   Label body = new Label();
   body.Text = I18n.T("Es la carpeta principal de Clancy, VIctory, Vodka, LMB o el runner que uses: la que contiene la carpeta mods. No elijas mods ni la carpeta del juego GTA VI.");
   body.Left = 32; body.Top = 98; body.Width = 716; body.Height = 50;
   body.ForeColor = Color.FromArgb(165, 158, 144);
   body.Font = new Font("Segoe UI", 10.5f);
   body.BackColor = Color.Transparent;
   Controls.Add(body);

   Label detected = new Label();
   detected.Text = I18n.T("Runners detectados en tu PC");
   detected.Left = 32; detected.Top = 158; detected.Width = 500;
   detected.Height = 26;
   detected.ForeColor = Color.FromArgb(226, 196, 116);
   detected.Font = new Font("Segoe UI", 11, FontStyle.Bold);
   detected.BackColor = Color.Transparent;
   Controls.Add(detected);

   ScanCandidates();

   list = new ListBox();
   list.Left = 32; list.Top = 190; list.Width = 716; list.Height = 232;
   list.BackColor = Color.FromArgb(16, 15, 18);
   list.ForeColor = Color.FromArgb(242, 238, 230);
   list.BorderStyle = BorderStyle.FixedSingle;
   list.Font = new Font("Segoe UI", 11);
   list.DrawMode = DrawMode.OwnerDrawFixed;
   list.ItemHeight = 46;
   list.IntegralHeight = false;
   list.AccessibleDescription = "__notranslate__";
   for (int i = 0; i < candRoots.Count; i++)
    list.Items.Add(candNames[i] + "  ·  " + candDetails[i]);
   list.DrawItem += DrawCandidate;
   list.SelectedIndexChanged += delegate(object s, EventArgs e)
   {
    if (syncing || list.SelectedIndex < 0) return;
    syncing = true;
    manual.Text = candRoots[list.SelectedIndex];
    syncing = false;
    ValidateManual();
   };
   list.DoubleClick += delegate(object s, EventArgs e)
   {
    if (list.SelectedIndex >= 0) Confirm();
   };
   Controls.Add(list);

   if (candRoots.Count == 0)
   {
    Label none = new Label();
    none.Text = I18n.T("No detecté runners en Descargas, Escritorio ni Documentos. Buscalo manualmente abajo.");
    none.Left = 48; none.Top = 282; none.Width = 684; none.Height = 52;
    none.ForeColor = Color.FromArgb(165, 158, 144);
    none.Font = new Font("Segoe UI", 11);
    none.BackColor = Color.Transparent;
    none.TextAlign = ContentAlignment.MiddleCenter;
    Controls.Add(none);
    none.BringToFront();
   }

   Label manualLabel = new Label();
   manualLabel.Text = I18n.T("Ruta manual");
   manualLabel.Left = 32; manualLabel.Top = 438; manualLabel.Width = 300;
   manualLabel.Height = 24;
   manualLabel.ForeColor = Color.FromArgb(165, 158, 144);
   manualLabel.Font = new Font("Segoe UI", 10.5f);
   manualLabel.BackColor = Color.Transparent;
   Controls.Add(manualLabel);

   manual = new TextBox();
   manual.Left = 32; manual.Top = 466; manual.Width = 512; manual.Height = 36;
   manual.BackColor = Color.FromArgb(20, 19, 23);
   manual.ForeColor = Color.FromArgb(242, 238, 230);
   manual.BorderStyle = BorderStyle.FixedSingle;
   manual.Font = new Font("Segoe UI", 11);
   manual.AccessibleDescription = "__notranslate__";
   manual.TextChanged += delegate(object s, EventArgs e)
   {
    if (!syncing) SyncListSelection();
    ValidateManual();
   };
   Controls.Add(manual);

   Button browse = MakeButton(I18n.T("Buscar carpeta…"), 560, 464, 188, false);
   browse.Click += delegate(object s, EventArgs e) { Browse(); };

   statusLabel = new Label();
   statusLabel.Text = "";
   statusLabel.Left = 32; statusLabel.Top = 516; statusLabel.Width = 716;
   statusLabel.Height = 52;
   statusLabel.ForeColor = Color.FromArgb(165, 158, 144);
   statusLabel.Font = new Font("Segoe UI", 10.5f);
   statusLabel.BackColor = Color.Transparent;
   Controls.Add(statusLabel);

   okBtn = MakeButton(I18n.T("Usar este runner"), 348, 584, 220, true);
   Button cancel = MakeButton(I18n.T("Cancelar"), 584, 584, 164, false);
   cancel.DialogResult = DialogResult.Cancel;
   okBtn.Click += delegate(object s, EventArgs e) { Confirm(); };
   AcceptButton = okBtn;
   CancelButton = cancel;

   // Preseleccion: el runner en uso si existe, si no el primer candidato.
   string start = "";
   try
   {
    if (Core.RunnerRoot != null && Core.RunnerRoot.Length > 0 &&
     Directory.Exists(Core.RunnerRoot)) start = Core.RunnerRoot;
   }
   catch { }
   if (start.Length == 0 && candRoots.Count > 0) start = candRoots[0];
   if (start.Length > 0)
   {
    syncing = true;
    manual.Text = start;
    syncing = false;
    SyncListSelection();
   }
   ValidateManual();
   I18n.Apply(this);
  }

  Button MakeButton(string text, int x, int y, int w, bool primary)
  {
   Button b = new Button();
   b.Text = text;
   b.Left = x; b.Top = y; b.Width = w; b.Height = 46;
   b.BackColor = primary ? Color.FromArgb(216, 184, 102) : Color.FromArgb(28, 26, 30);
   b.ForeColor = primary ? Color.FromArgb(26, 19, 7) : Color.FromArgb(226, 196, 116);
   b.Font = new Font("Segoe UI", 12, FontStyle.Bold);
   b.FlatStyle = FlatStyle.Flat;
   b.FlatAppearance.BorderColor = Color.FromArgb(122, 96, 42);
   b.FlatAppearance.BorderSize = 1;
   b.Cursor = Cursors.Hand;
   Controls.Add(b);
   return b;
  }

  void DrawCandidate(object sender, DrawItemEventArgs e)
  {
   if (e.Index < 0 || e.Index >= candRoots.Count) return;
   Graphics g = e.Graphics;
   bool sel = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
   using (SolidBrush b = new SolidBrush(sel
    ? Color.FromArgb(44, 37, 22) : Color.FromArgb(16, 15, 18)))
    g.FillRectangle(b, e.Bounds);
   if (sel)
    using (SolidBrush b = new SolidBrush(Color.FromArgb(201, 162, 75)))
     g.FillRectangle(b, e.Bounds.X, e.Bounds.Y + 6, 3, e.Bounds.Height - 12);
   using (Font f = new Font("Segoe UI", 12, FontStyle.Bold))
    TextRenderer.DrawText(g, candNames[e.Index], f,
     new Rectangle(e.Bounds.X + 14, e.Bounds.Y + 3, e.Bounds.Width - 28, 24),
     sel ? Color.FromArgb(246, 242, 233) : Color.FromArgb(242, 238, 230),
     TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
     TextFormatFlags.EndEllipsis);
   using (Font f = new Font("Segoe UI", 9.5f))
    TextRenderer.DrawText(g, candDetails[e.Index], f,
     new Rectangle(e.Bounds.X + 14, e.Bounds.Y + 25, e.Bounds.Width - 28, 20),
     Color.FromArgb(165, 158, 144),
     TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
     TextFormatFlags.EndEllipsis);
  }

  void ScanCandidates()
  {
   try
   {
    if (Core.RunnerRoot != null && Core.RunnerRoot.Length > 0)
     AddCandidate(Core.RunnerRoot);
   }
   catch { }
   List<string> bases = new List<string>();
   try
   {
    string profile = Environment.GetFolderPath(
     Environment.SpecialFolder.UserProfile);
    if (profile.Length > 0)
    {
     bases.Add(Path.Combine(profile, "Downloads"));
     bases.Add(Path.Combine(profile, "Desktop"));
     bases.Add(Path.Combine(profile, "Documents"));
    }
    string desk = Environment.GetFolderPath(
     Environment.SpecialFolder.DesktopDirectory);
    if (desk.Length > 0 && !bases.Contains(desk)) bases.Add(desk);
    string docs = Environment.GetFolderPath(
     Environment.SpecialFolder.MyDocuments);
    if (docs.Length > 0 && !bases.Contains(docs)) bases.Add(docs);
   }
   catch { }
   List<string> found = new List<string>();
   foreach (string baseDir in bases)
   {
    try
    {
     if (!Directory.Exists(baseDir)) continue;
     Collect(baseDir, found);
     foreach (string child in Directory.GetDirectories(baseDir))
     {
      Collect(child, found);
      try
      {
       foreach (string grand in Directory.GetDirectories(child))
        Collect(grand, found);
      }
      catch { }
     }
    }
    catch { }
   }
   found.Sort(delegate(string a, string b)
   {
    return string.Compare(Path.GetFileName(a.TrimEnd('\\')),
     Path.GetFileName(b.TrimEnd('\\')), true);
   });
   foreach (string root in found) AddCandidate(root);
  }

  void Collect(string root, List<string> found)
  {
   try
   {
    if (Directory.Exists(Path.Combine(root, "mods")) &&
     !found.Contains(root)) found.Add(root);
   }
   catch { }
  }

  void AddCandidate(string root)
  {
   try
   {
    if (root == null || root.Trim().Length == 0) return;
    root = root.Trim().TrimEnd('\\');
    if (root.Length == 2 && root[1] == ':') root += "\\";
    string mods = Path.Combine(root, "mods");
    if (!Directory.Exists(mods)) return;
    foreach (string existing in candMods)
     if (string.Equals(existing, mods, StringComparison.OrdinalIgnoreCase))
      return;
    string name = Core.RunnerNameForRoot(root);
    if (name.Length == 0) name = root;
    candRoots.Add(root);
    candMods.Add(mods);
    candNames.Add(name);
    candDetails.Add(root + "  ·  " + Tags(root, mods));
   }
   catch { }
  }

  string Tags(string root, string mods)
  {
   List<string> tags = new List<string>();
   try
   {
    if (File.Exists(Path.Combine(root, "launcher.ini"))) tags.Add("launcher.ini");
    bool menyoo = false, kerosene = false;
    foreach (string file in Directory.GetFiles(mods))
    {
     string n = Path.GetFileName(file).ToLower();
     if (n.StartsWith("menyoo") && n.EndsWith(".dll")) menyoo = true;
     if (n.StartsWith("kerosene") && n.EndsWith(".dll")) kerosene = true;
    }
    if (!menyoo && Directory.Exists(Path.Combine(mods, "menyooStuff")))
     menyoo = true;
    if (menyoo) tags.Add("Menyoo");
    if (kerosene) tags.Add("Kerosene");
    tags.Add(I18n.T(LoaderReady(mods)
     ? "loader loose listo" : "loader loose falta"));
   }
   catch { }
   return string.Join(" · ", tags.ToArray());
  }

  static bool LoaderReady(string mods)
  {
   return File.Exists(Path.Combine(mods, "vicerpf_mods.dll")) &&
    Directory.Exists(Path.Combine(mods, "loose"));
  }

  // Valida si es carpeta principal (contiene mods) o la propia carpeta mods.
  static string ResolveMods(string path)
  {
   if (path == null) return null;
   string p = path.Trim().Trim('"').Trim();
   if (p.Length == 0) return null;
   p = p.TrimEnd('\\');
   if (p.Length == 2 && p[1] == ':') p += "\\";
   try
   {
    string mods = Path.Combine(p, "mods");
    if (Directory.Exists(mods)) return mods;
    if (Directory.Exists(p) &&
     string.Equals(Path.GetFileName(p.TrimEnd('\\')), "mods",
      StringComparison.OrdinalIgnoreCase)) return p;
   }
   catch { }
   return null;
  }

  void SyncListSelection()
  {
   string p = manual.Text.Trim().TrimEnd('\\');
   int idx = -1;
   for (int i = 0; i < candRoots.Count; i++)
    if (string.Equals(candRoots[i].TrimEnd('\\'), p,
     StringComparison.OrdinalIgnoreCase)) idx = i;
   syncing = true;
   list.SelectedIndex = idx;
   syncing = false;
  }

  void ValidateManual()
  {
   string mods = ResolveMods(manual.Text);
   if (mods != null)
   {
    string root = Path.GetDirectoryName(mods.TrimEnd('\\'));
    statusLabel.Text = I18n.T("Runner válido") + "  ·  " +
     Tags(root == null ? "" : root, mods) + "\r\n" + mods;
    statusLabel.ForeColor = Color.FromArgb(170, 220, 160);
    okBtn.Enabled = true;
   }
   else
   {
    okBtn.Enabled = false;
    if (manual.Text.Trim().Length == 0)
    {
     statusLabel.Text = "";
    }
    else
    {
     statusLabel.Text = I18n.T("Esa carpeta no parece un runner: adentro tiene que estar la carpeta mods. Elegí la carpeta principal, no mods ni el juego.");
     statusLabel.ForeColor = Color.FromArgb(230, 170, 130);
    }
   }
  }

  void Browse()
  {
   using (FolderBrowserDialog d = new FolderBrowserDialog())
   {
    d.Description = I18n.T("Elegí la carpeta principal del runner (la que contiene mods)");
    d.ShowNewFolderButton = false;
    string cur = manual.Text.Trim();
    try
    {
     if (cur.Length > 0 && Directory.Exists(cur)) d.SelectedPath = cur;
     else
      d.SelectedPath = Environment.GetFolderPath(
       Environment.SpecialFolder.UserProfile);
    }
    catch { }
    if (d.ShowDialog(this) == DialogResult.OK)
     manual.Text = d.SelectedPath;
   }
  }

  void Confirm()
  {
   string mods = ResolveMods(manual.Text);
   if (mods == null) { ValidateManual(); return; }
   ChosenModsDir = mods;
   DialogResult = DialogResult.OK;
   Close();
  }
 }
}
