# NGRA表达式文法定义文档

## 基本类型

NGRA pattern具有两种基本类型：token和seq

### token

token是数据的节点，可以使用表达式进行创建或者转换。

token具有属性，表达式中可以使用属性进行“半上下文”精细匹配。

使用下面的方法可以定义一种token：

``` ngra

token <token_name> {
    <type> <property_name>,
}

```

一个token可以有很多的属性。

NGRA将提供下面的基本token类型：

token  
seq  
integer  
float  
string  
char  

非常值得注意的是，seq是一种token，因为其表示了一个序列中的一个可定义部分，且可以进行拼接。

### seq

seq是token按照一定规则线性排列形成的序列。

使用下面的文法可以定义一种seq，其中seq可以是匿名的

```  ngra

seq(<token_type>) <seq_name>? : <general_regualr_expression>

```

应当使用NGRA的扩展正则文法描述seq。

### 使用seq创建token

一个seq可以被捕获为一个token，使用下面的语法：

``` ngra

seq(<token_type>) <seq_name>: <general_regualr_expression>
    -> <new_token_type>(<property_name>:<seq_name>.<property_name>)

```

seq应当指明其使用的token输入，从而其表达式调用的只能是生成这种token的seq，处理这种token的无生成seq，以及这种token本身
需要注意的是，用于创建token时，seq不可以是匿名的。应当指定生成token的全部属性值

## 文法

NGRA序列描述文件中使用的文法和现行常用的字符串正则表达式基本一致，但是依然存在一定差异。  
基本一致的部分将逐步整理列出，目前先整理不一致的文法：

### 调用文法

下面的例子展示了调用一个seq并命名其结果的例子

``` ngra

#global:char

 abc<find_def>:def{length = 3}

```

这个例子中，对字符序列进行识别，要求在abc之后执行名为find_def的seq，并且要求返回的名为def的结果，这个def应当长度为3。
