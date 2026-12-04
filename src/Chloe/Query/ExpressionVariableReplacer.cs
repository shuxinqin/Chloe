using Chloe.QueryExpressions;
using Chloe.Reflection;
using System.Linq.Expressions;

namespace Chloe.Query
{
    /// <summary>
    /// 用插槽替换表达树中的变量和 Chloe.ConstantWrapper 对象
    /// </summary>
    public class ExpressionVariableReplacer : QueryExpressionVisitor
    {
        List<object> _variables = new List<object>();

        public static QueryExpression Replace(QueryExpression queryExpression, out List<object> variables)
        {
            ExpressionVariableReplacer replacer = new ExpressionVariableReplacer();
            QueryExpression exp = queryExpression.Accept(replacer);
            variables = replacer._variables;
            return exp;
        }

        protected override Expression VisitConstant(ConstantExpression node)
        {
            if (Utils.IsVariableWrapperType(node.Type) || Utils.IsChloeConstantWrapperType(node.Type))
            {
                Type slotType = typeof(VariableSlot<>).MakeGenericType(node.Type);
                var slot = slotType.GetConstructor(new Type[] { typeof(int) }).FastCreateInstance(this._variables.Count);
                this._variables.Add(node.Value);
                return Expression.MakeMemberAccess(Expression.Constant(slot, slotType), slotType.GetProperty(nameof(VariableSlot<int>.Value)));
            }

            /*
             * 处理 QueryObjectExpressionTransformer 中对子查询的包装（在 QueryObjectExpressionTransformer.MakeWrapper 方法里）
            var q = DbContext.Query<Person>();
            for (int i = 0; i < 10; i++)
            {
                var age = i;
                var subQuery = q.Where(a => a.Age.Value == age);

                var a = q.Select(a => new
                {
                    s = subQuery.Sum(y => y.Id)  //处理这种在子查询中的 subQuery
                }).ToList();

                var a1 = q.Select(a => new
                {
                    s = subQuery.Sum(y => y.Id)
                }).ToList();
            }
             */
            QueryExpression innerQuery = node.Value as QueryExpression;
            if (innerQuery != null)
            {
                QueryExpression replaced = innerQuery.Accept(this);
                return Expression.Constant(replaced, node.Type);
            }

            return base.VisitConstant(node);
        }
    }
}
