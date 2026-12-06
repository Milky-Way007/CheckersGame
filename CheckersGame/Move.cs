using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CheckersGame//нужен чтобы "связать" с остальными классами- обертка
{
    public class Move
    {
        public int FromX, FromY;// откуда шашка идет
        public int ToX, ToY; //клетка откуда пришла шашка 
        public List<(int x, int y)> Captured = new List<(int x, int y)>();//тут просмотр где стоят шашки врага. какие можно уничтожить
        public bool IsCapture => Captured.Count > 0;// если true- взятие шашки
    }
}
