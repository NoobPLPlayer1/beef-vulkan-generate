using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml;

namespace BeefConstruct
{
    public static class XMLUtility
    {
        public static void SortInclusive(this IEnumerable<XmlNode> node, params (List<XmlNode> Bucket, Func<XmlNode, bool> Filter)[] items)
        {
            foreach (XmlNode child in node)
                child.SortInclusive(items);
        }
        public static void SortInclusive(this XmlNode node, params (List<XmlNode> Bucket, Func<XmlNode, bool> Filter)[] items)
        {
            foreach (var item in items)
                if (item.Filter(node))
                    item.Bucket.Add(node);

            foreach (XmlNode child in node)
                child.SortInclusive(items);
        }
        public static void SortExclusive(this IEnumerable<XmlNode> node, params (List<XmlNode> Bucket, Func<XmlNode, bool> Filter)[] items)
        {
            foreach (XmlNode child in node)
                child.SortExclusive(items);
        }
        public static void SortExclusive(this XmlNode node, params (List<XmlNode> Bucket, Func<XmlNode, bool> Filter)[] items)
        {
            foreach (var item in items)
                if (item.Filter(node))
                {
                    item.Bucket.Add(node);
                    break;
                }

            foreach (XmlNode child in node)
                child.SortExclusive(items);
        }
        public static IEnumerable<XmlNode> SearchDeep(this IEnumerable<XmlNode> node, params Func<XmlNode, bool>[] filters)
        {
            foreach (XmlNode child in node)
                foreach (var result in child.SearchDeep(filters))
                    yield return result;
        }
        public static IEnumerable<XmlNode> SearchShallow(this IEnumerable<XmlNode> node, params Func<XmlNode, bool>[] filters)
        {
            foreach (XmlNode child in node)
                foreach (var result in child.SearchShallow(filters))
                    yield return result;
        }
        public static IEnumerable<XmlNode> SearchDeep(this XmlNode node, params Func<XmlNode, bool>[] filters)
        {
            foreach (var filter in filters)
                if (filter(node))
                    goto NoYield;
            yield return node;
        NoYield:
            foreach (XmlNode child in node)
                foreach (var result in child.SearchDeep(filters))
                    yield return result;
        }
        public static IEnumerable<XmlNode> SearchShallow(this XmlNode node, params Func<XmlNode, bool>[] filters)
        {
            foreach (var filter in filters)
                if (filter(node))
                    goto NoYield;
            yield return node;
            yield break;
        NoYield:
            foreach (XmlNode child in node)
                foreach (var result in child.SearchShallow(filters))
                    yield return result;
        }

        public static Func<XmlNode, bool> Not(Func<XmlNode, bool> filterTag) => (node) => !filterTag(node);
        public static Func<XmlNode, bool> Tag(Func<string, bool> filterTag) => (node) => filterTag(node.Name);
        public static Func<XmlNode, bool> InnerText(Func<string, bool> filterTag) => (node) => filterTag(node.InnerText);
        public static Func<XmlNode, bool> HasAttribute(string attribute) =>  (node) => node.Attributes?[attribute] is not null;
        public static Func<XmlNode, bool> Attribute(string attribute, Func<string, bool> filterTag) => (node) => 
        { 
            string value = node.Attributes?[attribute]?.Value; 
            if (value is null) 
                return false; 
            else 
                return filterTag(value); 
        };
        public static Func<XmlNode, bool> AnyDirectChild(Func<XmlNode, bool> filterTag) => (node) =>
        {
            foreach (XmlNode child in node)
                if (filterTag(child))
                    return true;
            return false;
        };
        public static Func<XmlNode, bool> ParentHas(Func<XmlNode, bool> filterTag) => (node) =>
        {
            if (node.ParentNode is null)
                return false;
            return filterTag(node.ParentNode);
        };

        public static Func<string, bool> sOr(params Func<string, bool>[] filters) => (node) =>
        {
            foreach (var filter in filters)
                if (filter(node))
                    return true;
            return false;
        };
        public static Func<XmlNode, bool> Or(params Func<XmlNode, bool>[] filters) => (node) =>
        {
            foreach (var filter in filters)
                if (filter(node))
                    return true;
            return false;
        };
        public static Func<XmlNode, bool> And(params Func<XmlNode, bool>[] filters) => (node) =>
        {
            foreach (var filter in filters)
                if (!filter(node))
                    return false;
            return true;
        };
    }
}
